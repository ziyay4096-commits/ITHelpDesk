using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Models;
using ITHelpDesk.ServiceDesk.Core.Services;
using ITHelpDesk.ServiceDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Services;

public class AgentCommandService : IAgentCommandService
{
    private readonly ServiceDeskDbContext _context;

    public AgentCommandService(ServiceDeskDbContext context)
    {
        _context = context;
    }

    public async Task<AgentCommand> QueueCommandAsync(AgentCommand command, CancellationToken cancellationToken = default)
    {
        command.Status = AgentCommandStatus.Pending;
        command.CreatedUtc = DateTime.UtcNow;
        command.LeaseToken = Guid.NewGuid();
        command.RetryCount = 0;
        command.MaxRetryCount = command.MaxRetryCount <= 0 ? 3 : command.MaxRetryCount;
        command.FailureReason = null;

        await _context.AgentCommands.AddAsync(command, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return command;
    }

    public async Task<IReadOnlyList<AgentCommand>> GetCommandsAsync(long kartId, CancellationToken cancellationToken = default)
    {
        return await _context.AgentCommands
            .AsNoTracking()
            .Where(c => c.KartId == kartId)
            .OrderByDescending(c => c.CreatedUtc)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AgentCommand>> LeasePendingCommandsAsync(long kartId, int maxCount, CancellationToken cancellationToken = default)
    {
        await ReleaseStaleCommandsInternalAsync(TimeSpan.FromMinutes(15), cancellationToken);

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var pending = await _context.AgentCommands
            .Where(c => c.KartId == kartId && c.Status == AgentCommandStatus.Pending && c.RetryCount < c.MaxRetryCount)
            .OrderBy(c => c.CreatedUtc)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var command in pending)
        {
            command.Status = AgentCommandStatus.InProgress;
            command.StartedUtc = now;
            command.LeaseToken = Guid.NewGuid();
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return pending;
    }

    public async Task<AgentCommand?> GetCommandAsync(long commandId, CancellationToken cancellationToken = default)
    {
        return await _context.AgentCommands.AsNoTracking().FirstOrDefaultAsync(c => c.AgentCommandId == commandId, cancellationToken);
    }

    public async Task<AgentCommand> CompleteCommandAsync(long commandId, Guid leaseToken, string? resultJson, CancellationToken cancellationToken = default)
    {
        var command = await _context.AgentCommands.FirstOrDefaultAsync(c => c.AgentCommandId == commandId, cancellationToken)
                      ?? throw new InvalidOperationException($"Agent command {commandId} bulunamadı.");

        if (command.Status != AgentCommandStatus.InProgress || command.LeaseToken != leaseToken)
        {
            throw new InvalidOperationException("Command is not leased by this agent.");
        }

        command.Status = AgentCommandStatus.Completed;
        command.CompletedUtc = DateTime.UtcNow;
        command.ResultJson = resultJson;
        command.FailureReason = null;

        await _context.SaveChangesAsync(cancellationToken);
        return command;
    }

    public async Task<AgentCommand> FailCommandAsync(long commandId, Guid leaseToken, string failureReason, CancellationToken cancellationToken = default)
    {
        var command = await _context.AgentCommands.FirstOrDefaultAsync(c => c.AgentCommandId == commandId, cancellationToken)
                      ?? throw new InvalidOperationException($"Agent command {commandId} bulunamadı.");

        if (command.Status != AgentCommandStatus.InProgress || command.LeaseToken != leaseToken)
        {
            throw new InvalidOperationException("Command is not leased by this agent.");
        }

        var now = DateTime.UtcNow;
        command.RetryCount++;
        command.Status = AgentCommandStatus.Failed;
        command.CompletedUtc = now;
        command.FailureReason = failureReason;

        await _context.SaveChangesAsync(cancellationToken);
        return command;
    }

    public async Task<AgentCommand> CancelCommandAsync(long commandId, CancellationToken cancellationToken = default)
    {
        var command = await _context.AgentCommands.FirstOrDefaultAsync(c => c.AgentCommandId == commandId, cancellationToken)
                      ?? throw new InvalidOperationException($"Agent command {commandId} bulunamadı.");

        if (command.Status is AgentCommandStatus.Completed or AgentCommandStatus.Failed)
        {
            throw new InvalidOperationException("Completed commands cannot be cancelled.");
        }

        command.Status = AgentCommandStatus.Cancelled;
        command.CompletedUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return command;
    }

    public async Task<AgentCommand> RetryCommandAsync(long commandId, CancellationToken cancellationToken = default)
    {
        var command = await _context.AgentCommands.FirstOrDefaultAsync(c => c.AgentCommandId == commandId, cancellationToken)
                      ?? throw new InvalidOperationException($"Agent command {commandId} bulunamadı.");

        if (command.RetryCount >= command.MaxRetryCount)
        {
            throw new InvalidOperationException("Command has reached maximum retry attempts.");
        }

        command.Status = AgentCommandStatus.Pending;
        command.StartedUtc = null;
        command.CompletedUtc = null;
        command.LeaseToken = Guid.NewGuid();
        command.CreatedUtc = DateTime.UtcNow;
        command.FailureReason = null;

        await _context.SaveChangesAsync(cancellationToken);
        return command;
    }

    public async Task<int> RetryFailedCommandsAsync(int maxRetries, CancellationToken cancellationToken = default)
    {
        var query = _context.AgentCommands
            .Where(c => c.Status == AgentCommandStatus.Failed && c.RetryCount < c.MaxRetryCount)
            .OrderBy(c => c.CompletedUtc ?? c.CreatedUtc);

        IQueryable<AgentCommand> limitedQuery = query;
        if (maxRetries > 0)
        {
            limitedQuery = query.Take(maxRetries);
        }

        var commands = await limitedQuery.ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;

        foreach (var command in commands)
        {
            command.Status = AgentCommandStatus.Pending;
            command.StartedUtc = null;
            command.CompletedUtc = null;
            command.LeaseToken = Guid.NewGuid();
            command.CreatedUtc = now;
            command.FailureReason = null;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return commands.Count;
    }

    public async Task<int> ReleaseStaleCommandsAsync(TimeSpan staleThreshold, CancellationToken cancellationToken = default)
    {
        return await ReleaseStaleCommandsInternalAsync(staleThreshold, cancellationToken);
    }

    public async Task<AgentCommandSummaryModel> GetQueueSummaryAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var last24h = now.AddHours(-24);

        var pendingTask = _context.AgentCommands.AsNoTracking().CountAsync(c => c.Status == AgentCommandStatus.Pending, cancellationToken);
        var inProgressTask = _context.AgentCommands.AsNoTracking().CountAsync(c => c.Status == AgentCommandStatus.InProgress, cancellationToken);
        var failedTask = _context.AgentCommands.AsNoTracking().CountAsync(c => c.Status == AgentCommandStatus.Failed, cancellationToken);
        var cancelledTask = _context.AgentCommands.AsNoTracking().CountAsync(c => c.Status == AgentCommandStatus.Cancelled, cancellationToken);
        var completedLast24hTask = _context.AgentCommands.AsNoTracking().CountAsync(c => c.Status == AgentCommandStatus.Completed && c.CompletedUtc >= last24h, cancellationToken);
        var retryableFailedTask = _context.AgentCommands.AsNoTracking().CountAsync(c => c.Status == AgentCommandStatus.Failed && c.RetryCount < c.MaxRetryCount, cancellationToken);
        var totalTask = _context.AgentCommands.AsNoTracking().CountAsync(cancellationToken);

        await Task.WhenAll(pendingTask, inProgressTask, failedTask, cancelledTask, completedLast24hTask, retryableFailedTask, totalTask);

        return new AgentCommandSummaryModel
        {
            Pending = pendingTask.Result,
            InProgress = inProgressTask.Result,
            Failed = failedTask.Result,
            Cancelled = cancelledTask.Result,
            CompletedLast24h = completedLast24hTask.Result,
            RetryableFailed = retryableFailedTask.Result,
            Total = totalTask.Result
        };
    }

    private async Task<int> ReleaseStaleCommandsInternalAsync(TimeSpan staleThreshold, CancellationToken cancellationToken)
    {
        if (staleThreshold <= TimeSpan.Zero)
        {
            staleThreshold = TimeSpan.FromMinutes(15);
        }

        var cutoff = DateTime.UtcNow.Subtract(staleThreshold);

        var staleCommands = await _context.AgentCommands
            .Where(c => c.Status == AgentCommandStatus.InProgress && c.StartedUtc != null && c.StartedUtc <= cutoff)
            .ToListAsync(cancellationToken);

        if (staleCommands.Count == 0)
        {
            return 0;
        }

        var now = DateTime.UtcNow;
        foreach (var command in staleCommands)
        {
            command.RetryCount++;
            if (command.RetryCount >= command.MaxRetryCount)
            {
                command.Status = AgentCommandStatus.Failed;
                command.CompletedUtc = now;
            }
            else
            {
                command.Status = AgentCommandStatus.Pending;
                command.StartedUtc = null;
                command.CompletedUtc = null;
                command.LeaseToken = Guid.NewGuid();
            }

            command.FailureReason = $"Lease expired after {staleThreshold.TotalMinutes:F0} minutes.";
        }

        await _context.SaveChangesAsync(cancellationToken);
        return staleCommands.Count;
    }
}

