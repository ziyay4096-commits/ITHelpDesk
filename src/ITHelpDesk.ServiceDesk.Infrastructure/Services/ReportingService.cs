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

public class ReportingService : IReportingService
{
    private static readonly HashSet<string> OpenStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        TicketStatus.New,
        TicketStatus.InProgress,
        TicketStatus.PendingApproval,
        TicketStatus.Reopened
    };

    private readonly ServiceDeskDbContext _context;

    public ReportingService(ServiceDeskDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardOverviewModel> GetTicketOverviewAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var last24h = now.AddHours(-24);

        var ticketsQuery = _context.Tickets.AsNoTracking();

        if (fromUtc.HasValue)
        {
            ticketsQuery = ticketsQuery.Where(t => t.CreatedUtc >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            ticketsQuery = ticketsQuery.Where(t => t.CreatedUtc <= toUtc.Value);
        }

        var tickets = ticketsQuery;

        var totalTicketsTask = tickets.CountAsync(cancellationToken);
        var openTicketsTask = tickets.CountAsync(t => OpenStatuses.Contains(t.Status), cancellationToken);
        var createdLast24hTask = _context.Tickets.AsNoTracking().CountAsync(t => t.CreatedUtc >= last24h, cancellationToken);
        var resolvedLast24hTask = _context.Tickets.AsNoTracking().CountAsync(t => t.ResolvedUtc != null && t.ResolvedUtc >= last24h, cancellationToken);
        var statusGroupsTask = tickets.GroupBy(t => t.Status)
                                      .Select(g => new { Status = g.Key, Count = g.Count() })
                                      .ToListAsync(cancellationToken);
        var averageResolutionTask = _context.Tickets.AsNoTracking()
            .Where(t => t.ResolvedUtc != null && (!fromUtc.HasValue || t.CreatedUtc >= fromUtc.Value) && (!toUtc.HasValue || t.CreatedUtc <= toUtc.Value))
            .Select(t => (double?)EF.Functions.DateDiffMinute(t.CreatedUtc, t.ResolvedUtc!.Value))
            .AverageAsync(cancellationToken);

        await Task.WhenAll(totalTicketsTask, openTicketsTask, createdLast24hTask, resolvedLast24hTask, statusGroupsTask, averageResolutionTask);

        var ticketsByStatus = statusGroupsTask.Result
            .Where(g => !string.IsNullOrWhiteSpace(g.Status))
            .ToDictionary(g => g.Status!, g => g.Count, StringComparer.OrdinalIgnoreCase);

        var averageResolutionHours = averageResolutionTask.Result.HasValue
            ? Math.Round(averageResolutionTask.Result.Value / 60d, 2)
            : (double?)null;

        return new DashboardOverviewModel
        {
            TotalTickets = totalTicketsTask.Result,
            OpenTickets = openTicketsTask.Result,
            TicketsCreatedLast24h = createdLast24hTask.Result,
            TicketsResolvedLast24h = resolvedLast24hTask.Result,
            AverageResolutionHours = averageResolutionHours,
            TicketsByStatus = ticketsByStatus
        };
    }

    public async Task<SlaPerformanceModel> GetSlaSummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var last24h = now.AddHours(-24);
        var last7d = now.AddDays(-7);

        var activeSlasTask = _context.Slas.AsNoTracking().CountAsync(s => s.IsActive, cancellationToken);

        var breachesQuery = _context.SlaBreaches.AsNoTracking();
        if (fromUtc.HasValue)
        {
            breachesQuery = breachesQuery.Where(b => b.OccurredUtc >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            breachesQuery = breachesQuery.Where(b => b.OccurredUtc <= toUtc.Value);
        }

        var breachesLast24hTask = breachesQuery.CountAsync(b => b.OccurredUtc >= last24h, cancellationToken);
        var breachesLast7dTask = breachesQuery.CountAsync(b => b.OccurredUtc >= last7d, cancellationToken);

        var responseDiffsQuery = _context.Tickets.AsNoTracking()
            .Where(t => t.FirstResponseUtc != null);

        if (fromUtc.HasValue)
        {
            responseDiffsQuery = responseDiffsQuery.Where(t => t.CreatedUtc >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            responseDiffsQuery = responseDiffsQuery.Where(t => t.CreatedUtc <= toUtc.Value);
        }

        var averageResponseTask = responseDiffsQuery
            .Select(t => (double?)EF.Functions.DateDiffMinute(t.CreatedUtc, t.FirstResponseUtc!.Value))
            .AverageAsync(cancellationToken);

        var resolutionDiffsQuery = _context.Tickets.AsNoTracking()
            .Where(t => t.ResolvedUtc != null);

        if (fromUtc.HasValue)
        {
            resolutionDiffsQuery = resolutionDiffsQuery.Where(t => t.CreatedUtc >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            resolutionDiffsQuery = resolutionDiffsQuery.Where(t => t.CreatedUtc <= toUtc.Value);
        }

        var averageResolutionTask = resolutionDiffsQuery
            .Select(t => (double?)EF.Functions.DateDiffMinute(t.CreatedUtc, t.ResolvedUtc!.Value))
            .AverageAsync(cancellationToken);

        await Task.WhenAll(activeSlasTask, breachesLast24hTask, breachesLast7dTask, averageResponseTask, averageResolutionTask);

        double? Normalize(double? value) => value.HasValue ? Math.Round(value.Value, 2) : (double?)null;

        return new SlaPerformanceModel
        {
            ActiveSlas = activeSlasTask.Result,
            BreachesLast24h = breachesLast24hTask.Result,
            BreachesLast7d = breachesLast7dTask.Result,
            AverageResponseMinutes = Normalize(averageResponseTask.Result),
            AverageResolutionMinutes = Normalize(averageResolutionTask.Result)
        };
    }

    public async Task<AgentHealthReportModel> GetAgentHealthAsync(int lookbackMinutes, CancellationToken cancellationToken = default)
    {
        if (lookbackMinutes <= 0)
        {
            lookbackMinutes = 60;
        }

        var threshold = DateTime.UtcNow.AddMinutes(-lookbackMinutes);
        var last24h = DateTime.UtcNow.AddHours(-24);

        var knownAgentsTask = _context.AgentDevices.AsNoTracking()
            .CountAsync(cancellationToken);

        var onlineAgentsTask = _context.AgentDevices.AsNoTracking()
            .CountAsync(d => d.LastSeenUtc != null && d.LastSeenUtc >= threshold, cancellationToken);

        var pendingCommandsTask = _context.AgentCommands.AsNoTracking()
            .CountAsync(c => c.Status == AgentCommandStatus.Pending, cancellationToken);

        var inProgressCommandsTask = _context.AgentCommands.AsNoTracking()
            .CountAsync(c => c.Status == AgentCommandStatus.InProgress, cancellationToken);

        var failedCommandsTask = _context.AgentCommands.AsNoTracking()
            .CountAsync(c => c.Status == AgentCommandStatus.Failed, cancellationToken);

        var logsLast24hTask = _context.AgentLogs.AsNoTracking()
            .CountAsync(l => l.TimestampUtc >= last24h, cancellationToken);

        var activeAlertsTask = _context.AgentAlerts.AsNoTracking()
            .CountAsync(a => a.ResolvedUtc == null, cancellationToken);

        var agentsWithPolicyTask = _context.AgentDevices.AsNoTracking()
            .CountAsync(d => d.AgentPolicyId != null, cancellationToken);

        await Task.WhenAll(knownAgentsTask, onlineAgentsTask, pendingCommandsTask, inProgressCommandsTask, failedCommandsTask, logsLast24hTask, activeAlertsTask, agentsWithPolicyTask);

        var knownAgents = knownAgentsTask.Result;
        var onlineAgents = onlineAgentsTask.Result;
        var offlineAgents = Math.Max(knownAgents - onlineAgents, 0);

        return new AgentHealthReportModel
        {
            KnownAgents = knownAgents,
            OnlineAgents = onlineAgents,
            OfflineAgents = offlineAgents,
            PendingCommands = pendingCommandsTask.Result,
            InProgressCommands = inProgressCommandsTask.Result,
            FailedCommands = failedCommandsTask.Result,
            LogsLast24h = logsLast24hTask.Result,
            ActiveAlerts = activeAlertsTask.Result,
            AgentsWithPolicy = agentsWithPolicyTask.Result
        };
    }
}

