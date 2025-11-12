using System;
using System.Collections.Generic;
using System.Linq;
using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Models;
using ITHelpDesk.ServiceDesk.Core.Services;
using ITHelpDesk.ServiceDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Services;

public class TicketService : ITicketService
{
    private static readonly IReadOnlyDictionary<string, string[]> AllowedTransitions = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        [TicketStatus.New] = new[] { TicketStatus.InProgress, TicketStatus.PendingApproval, TicketStatus.Resolved, TicketStatus.Cancelled },
        [TicketStatus.InProgress] = new[] { TicketStatus.PendingApproval, TicketStatus.Resolved, TicketStatus.Cancelled },
        [TicketStatus.PendingApproval] = new[] { TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Cancelled },
        [TicketStatus.Resolved] = new[] { TicketStatus.Closed, TicketStatus.Reopened },
        [TicketStatus.Reopened] = new[] { TicketStatus.InProgress, TicketStatus.PendingApproval, TicketStatus.Resolved, TicketStatus.Cancelled },
        [TicketStatus.Closed] = new[] { TicketStatus.Reopened },
        [TicketStatus.Cancelled] = Array.Empty<string>()
    };

    private static readonly HashSet<string> FinalStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        TicketStatus.Resolved,
        TicketStatus.Closed,
        TicketStatus.Cancelled
    };

    private readonly ServiceDeskDbContext _context;

    public TicketService(ServiceDeskDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Ticket>> GetTicketsAsync(TicketQuery query, CancellationToken cancellationToken = default)
    {
        var normalizedPage = query.NormalizedPage;
        var normalizedPageSize = query.NormalizedPageSize;

        var dbQuery = _context.Tickets
            .AsNoTracking()
            .Include(t => t.Requester)
            .Include(t => t.OwnerTeam)
            .Include(t => t.AssignedUser)
            .OrderByDescending(t => t.CreatedUtc)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            dbQuery = dbQuery.Where(t => t.Status == query.Status);
        }

        if (query.OwnerTeamId.HasValue)
        {
            dbQuery = dbQuery.Where(t => t.OwnerTeamId == query.OwnerTeamId);
        }

        if (query.AssignedUserId.HasValue)
        {
            dbQuery = dbQuery.Where(t => t.AssignedUserId == query.AssignedUserId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            dbQuery = dbQuery.Where(t =>
                t.TicketNumber.Contains(term) ||
                t.Title.Contains(term) ||
                (t.Description != null && t.Description.Contains(term)));
        }

        dbQuery = dbQuery
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize);

        return await dbQuery.ToListAsync(cancellationToken);
    }

    public async Task<Ticket?> GetTicketAsync(long ticketId, CancellationToken cancellationToken = default)
    {
        return await BuildTicketDetailQuery()
            .FirstOrDefaultAsync(t => t.TicketId == ticketId, cancellationToken);
    }

    public async Task<Ticket> CreateTicketAsync(Ticket ticket, int createdByUserId, CancellationToken cancellationToken = default)
    {
        if (ticket is null)
        {
            throw new ArgumentNullException(nameof(ticket));
        }

        if (string.IsNullOrWhiteSpace(ticket.TicketNumber))
        {
            ticket.TicketNumber = await GenerateTicketNumberAsync(cancellationToken);
        }

        var utcNow = DateTime.UtcNow;
        ticket.CreatedUtc = utcNow;
        ticket.UpdatedUtc = utcNow;
        ticket.Status = string.IsNullOrWhiteSpace(ticket.Status) ? TicketStatus.New : ticket.Status;
        ticket.Priority = string.IsNullOrWhiteSpace(ticket.Priority) ? "Medium" : ticket.Priority;

        await ApplySlaTargetsAsync(ticket, utcNow, cancellationToken, forceUpdate: !ticket.DueUtc.HasValue);

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        Ticket? createdTicket;

        try
        {
            await _context.Tickets.AddAsync(ticket, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            var history = new TicketHistory
            {
                TicketId = ticket.TicketId,
                ChangedByUserId = createdByUserId,
                ChangeType = "Created",
                ToValue = ticket.Status,
                CreatedUtc = utcNow
            };

            await _context.TicketHistory.AddAsync(history, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            createdTicket = await BuildTicketDetailQuery()
                .FirstAsync(t => t.TicketId == ticket.TicketId, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return createdTicket;
    }

    public async Task<Ticket> UpdateTicketAsync(long ticketId, TicketUpdateModel updateModel, int updatedByUserId, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.TicketId == ticketId, cancellationToken);
        if (ticket is null)
        {
            throw new InvalidOperationException($"Ticket {ticketId} bulunamadı.");
        }

        var utcNow = DateTime.UtcNow;
        var historyEntries = new List<TicketHistory>();

        void TrackChange(string fieldName, string? fromValue, string? toValue)
        {
            if (fromValue == toValue)
            {
                return;
            }

            historyEntries.Add(new TicketHistory
            {
                TicketId = ticketId,
                ChangedByUserId = updatedByUserId,
                ChangeType = "Updated",
                FieldName = fieldName,
                FromValue = fromValue,
                ToValue = toValue,
                CreatedUtc = utcNow
            });
        }

        if (updateModel.Title is not null)
        {
            TrackChange("Title", ticket.Title, updateModel.Title);
            ticket.Title = updateModel.Title;
        }

        if (updateModel.Description is not null)
        {
            TrackChange("Description", ticket.Description, updateModel.Description);
            ticket.Description = updateModel.Description;
        }

        if (updateModel.Status is not null &&
            !string.Equals(updateModel.Status, ticket.Status, StringComparison.OrdinalIgnoreCase))
        {
            await ApplyStatusTransitionAsync(ticket, updateModel.Status, updatedByUserId, reason: null, comment: null, utcNow, historyEntries, cancellationToken);
        }

        if (updateModel.Priority is not null)
        {
            TrackChange("Priority", ticket.Priority, updateModel.Priority);
            ticket.Priority = updateModel.Priority;
        }

        if (updateModel.Category is not null)
        {
            TrackChange("Category", ticket.Category, updateModel.Category);
            ticket.Category = updateModel.Category;
        }

        if (updateModel.Subcategory is not null)
        {
            TrackChange("Subcategory", ticket.Subcategory, updateModel.Subcategory);
            ticket.Subcategory = updateModel.Subcategory;
        }

        if (updateModel.OwnerTeamId.HasValue)
        {
            TrackChange("OwnerTeamId", ticket.OwnerTeamId?.ToString(), updateModel.OwnerTeamId.Value.ToString());
            ticket.OwnerTeamId = updateModel.OwnerTeamId;
        }

        if (updateModel.AssignedUserId.HasValue)
        {
            TrackChange("AssignedUserId", ticket.AssignedUserId?.ToString(), updateModel.AssignedUserId.Value.ToString());
            ticket.AssignedUserId = updateModel.AssignedUserId;
        }

        if (updateModel.SlaId.HasValue)
        {
            TrackChange("SlaId", ticket.SlaId?.ToString(), updateModel.SlaId.Value.ToString());
            ticket.SlaId = updateModel.SlaId;
        }

        if (updateModel.DueUtc.HasValue)
        {
            TrackChange("DueUtc", ticket.DueUtc?.ToString("O"), updateModel.DueUtc.Value.ToString("O"));
            ticket.DueUtc = updateModel.DueUtc;
        }

        if (updateModel.Impact is not null)
        {
            TrackChange("Impact", ticket.Impact, updateModel.Impact);
            ticket.Impact = updateModel.Impact;
        }

        if (updateModel.Urgency is not null)
        {
            TrackChange("Urgency", ticket.Urgency, updateModel.Urgency);
            ticket.Urgency = updateModel.Urgency;
        }

        if (updateModel.Tags is not null)
        {
            TrackChange("Tags", ticket.Tags, updateModel.Tags);
            ticket.Tags = updateModel.Tags;
        }

        ticket.UpdatedUtc = utcNow;

        if (historyEntries.Count > 0)
        {
            await _context.TicketHistory.AddRangeAsync(historyEntries, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);

        var updatedTicket = await BuildTicketDetailQuery()
            .FirstAsync(t => t.TicketId == ticketId, cancellationToken);

        return updatedTicket;
    }

    public async Task<Ticket> TransitionTicketAsync(long ticketId, TicketTransitionModel transition, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.Tickets
            .Include(t => t.Sla)
            .FirstOrDefaultAsync(t => t.TicketId == ticketId, cancellationToken);

        if (ticket is null)
        {
            throw new InvalidOperationException($"Ticket {ticketId} bulunamadı.");
        }

        var utcNow = DateTime.UtcNow;
        var historyEntries = new List<TicketHistory>();

        await ApplyStatusTransitionAsync(ticket, transition.TargetStatus, transition.UserId, transition.Reason, transition.Comment, utcNow, historyEntries, cancellationToken);

        if (historyEntries.Count > 0)
        {
            await _context.TicketHistory.AddRangeAsync(historyEntries, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return await BuildTicketDetailQuery()
            .FirstAsync(t => t.TicketId == ticketId, cancellationToken);
    }

    public async Task AddWorklogAsync(long ticketId, Worklog worklog, CancellationToken cancellationToken = default)
    {
        var exists = await _context.Tickets.AnyAsync(t => t.TicketId == ticketId, cancellationToken);
        if (!exists)
        {
            throw new InvalidOperationException($"Ticket {ticketId} bulunamadı.");
        }

        worklog.TicketId = ticketId;
        worklog.WorkDateUtc = worklog.WorkDateUtc == default ? DateTime.UtcNow : worklog.WorkDateUtc;

        await _context.Worklogs.AddAsync(worklog, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Worklog>> GetWorklogsAsync(long ticketId, CancellationToken cancellationToken = default)
    {
        return await _context.Worklogs
            .AsNoTracking()
            .Include(w => w.User)
            .Where(w => w.TicketId == ticketId)
            .OrderByDescending(w => w.WorkDateUtc)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Ticket> BuildTicketDetailQuery()
    {
        return _context.Tickets
            .AsNoTracking()
            .Include(t => t.Requester)
            .Include(t => t.OwnerTeam)
            .Include(t => t.AssignedUser)
            .Include(t => t.Worklogs)
                .ThenInclude(w => w.User)
            .Include(t => t.Attachments)
            .Include(t => t.History)
                .ThenInclude(h => h.ChangedBy);
    }

    private static void EnsureTransitionAllowed(string currentStatus, string targetStatus)
    {
        var current = string.IsNullOrWhiteSpace(currentStatus) ? TicketStatus.New : currentStatus;
        if (!AllowedTransitions.TryGetValue(current, out var validTargets) ||
            !validTargets.Contains(targetStatus, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Transition from '{current}' to '{targetStatus}' is not allowed.");
        }
    }

    private static string? FormatDate(DateTime? value) => value?.ToString("O");

    private static TicketHistory CreateHistory(long ticketId, int userId, string changeType, string? fieldName, string? fromValue, string? toValue, DateTime utcNow) =>
        new()
        {
            TicketId = ticketId,
            ChangedByUserId = userId,
            ChangeType = changeType,
            FieldName = fieldName,
            FromValue = fromValue,
            ToValue = toValue,
            CreatedUtc = utcNow
        };

    private static void AddHistoryIfChanged(ICollection<TicketHistory> historyEntries, long ticketId, int userId, string changeType, string? fieldName, string? fromValue, string? toValue, DateTime utcNow)
    {
        if (string.Equals(fromValue, toValue, StringComparison.Ordinal))
        {
            return;
        }

        historyEntries.Add(CreateHistory(ticketId, userId, changeType, fieldName, fromValue, toValue, utcNow));
    }

    private async Task<bool> ApplySlaTargetsAsync(Ticket ticket, DateTime referenceUtc, CancellationToken cancellationToken, bool forceUpdate)
    {
        if (!ticket.SlaId.HasValue)
        {
            return false;
        }

        var sla = ticket.Sla ??
                  await _context.Slas
                      .AsNoTracking()
                      .FirstOrDefaultAsync(s => s.SlaId == ticket.SlaId, cancellationToken);

        if (sla?.TargetResolutionMin is null or <= 0)
        {
            return false;
        }

        var originalDue = ticket.DueUtc;
        if (forceUpdate || !ticket.DueUtc.HasValue)
        {
            ticket.DueUtc = referenceUtc.AddMinutes(sla.TargetResolutionMin.Value);
        }

        return ticket.DueUtc != originalDue;
    }

    private async Task ApplyStatusTransitionAsync(
        Ticket ticket,
        string targetStatus,
        int changedByUserId,
        string? reason,
        string? comment,
        DateTime utcNow,
        IList<TicketHistory> historyEntries,
        CancellationToken cancellationToken)
    {
        EnsureTransitionAllowed(ticket.Status, targetStatus);

        var originalStatus = ticket.Status;
        AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "Status", originalStatus, targetStatus, utcNow);

        ticket.Status = targetStatus;
        ticket.UpdatedUtc = utcNow;

        switch (targetStatus)
        {
            case TicketStatus.InProgress:
                if (!ticket.FirstResponseUtc.HasValue)
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "FirstResponseUtc", FormatDate(ticket.FirstResponseUtc), FormatDate(utcNow), utcNow);
                    ticket.FirstResponseUtc = utcNow;
                }

                if (!string.IsNullOrEmpty(ticket.PendingReason))
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "PendingReason", ticket.PendingReason, null, utcNow);
                    ticket.PendingReason = null;
                }
                break;

            case TicketStatus.PendingApproval:
                if (!string.IsNullOrWhiteSpace(reason))
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "PendingReason", ticket.PendingReason, reason, utcNow);
                    ticket.PendingReason = reason;
                }
                else if (!string.IsNullOrWhiteSpace(comment))
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "PendingReason", ticket.PendingReason, comment, utcNow);
                    ticket.PendingReason = comment;
                }
                break;

            case TicketStatus.Resolved:
                if (!ticket.ResolvedUtc.HasValue)
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "ResolvedUtc", FormatDate(ticket.ResolvedUtc), FormatDate(utcNow), utcNow);
                    ticket.ResolvedUtc = utcNow;
                }

                if (!string.IsNullOrWhiteSpace(comment))
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "ResolutionSummary", ticket.ResolutionSummary, comment, utcNow);
                    ticket.ResolutionSummary = comment;
                }

                if (!string.IsNullOrEmpty(ticket.PendingReason))
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "PendingReason", ticket.PendingReason, null, utcNow);
                    ticket.PendingReason = null;
                }
                break;

            case TicketStatus.Closed:
                if (!ticket.ResolvedUtc.HasValue)
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "ResolvedUtc", FormatDate(ticket.ResolvedUtc), FormatDate(utcNow), utcNow);
                    ticket.ResolvedUtc = utcNow;
                }

                AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "ClosedUtc", FormatDate(ticket.ClosedUtc), FormatDate(utcNow), utcNow);
                ticket.ClosedUtc = utcNow;

                if (!string.IsNullOrEmpty(ticket.PendingReason))
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "PendingReason", ticket.PendingReason, null, utcNow);
                    ticket.PendingReason = null;
                }
                break;

            case TicketStatus.Reopened:
                if (ticket.ResolvedUtc.HasValue)
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "ResolvedUtc", FormatDate(ticket.ResolvedUtc), null, utcNow);
                    ticket.ResolvedUtc = null;
                }

                if (ticket.ClosedUtc.HasValue)
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "ClosedUtc", FormatDate(ticket.ClosedUtc), null, utcNow);
                    ticket.ClosedUtc = null;
                }

                if (!string.IsNullOrEmpty(ticket.ResolutionSummary))
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "ResolutionSummary", ticket.ResolutionSummary, null, utcNow);
                    ticket.ResolutionSummary = null;
                }

                if (!string.IsNullOrEmpty(ticket.PendingReason))
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "PendingReason", ticket.PendingReason, null, utcNow);
                    ticket.PendingReason = null;
                }

                break;

            case TicketStatus.Cancelled:
                AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "ClosedUtc", FormatDate(ticket.ClosedUtc), FormatDate(utcNow), utcNow);
                ticket.ClosedUtc = utcNow;

                if (!string.IsNullOrWhiteSpace(reason))
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "PendingReason", ticket.PendingReason, reason, utcNow);
                    ticket.PendingReason = reason;
                }
                else if (!string.IsNullOrWhiteSpace(comment))
                {
                    AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "PendingReason", ticket.PendingReason, comment, utcNow);
                    ticket.PendingReason = comment;
                }
                break;
        }

        if (FinalStatuses.Contains(targetStatus))
        {
            if (ticket.DueUtc.HasValue)
            {
                AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "DueUtc", FormatDate(ticket.DueUtc), null, utcNow);
                ticket.DueUtc = null;
            }
        }
        else
        {
            var originalDue = ticket.DueUtc;
            var forceDueUpdate = targetStatus == TicketStatus.Reopened;
            var reference = forceDueUpdate ? utcNow : ticket.CreatedUtc;
            var dueChanged = await ApplySlaTargetsAsync(ticket, reference, cancellationToken, forceDueUpdate);
            if (dueChanged)
            {
                AddHistoryIfChanged(historyEntries, ticket.TicketId, changedByUserId, "Transition", "DueUtc", FormatDate(originalDue), FormatDate(ticket.DueUtc), utcNow);
            }
        }
    }

    private async Task<string> GenerateTicketNumberAsync(CancellationToken cancellationToken)
    {
        var prefix = $"ITH-{DateTime.UtcNow:yyyyMMdd}";
        var latestForDay = await _context.Tickets
            .Where(t => t.TicketNumber.StartsWith(prefix))
            .OrderByDescending(t => t.TicketNumber)
            .Select(t => t.TicketNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var nextSequence = 1;
        if (!string.IsNullOrEmpty(latestForDay) &&
            int.TryParse(latestForDay[(prefix.Length + 1)..], out var parsed))
        {
            nextSequence = parsed + 1;
        }

        return $"{prefix}-{nextSequence:0000}";
    }
}

