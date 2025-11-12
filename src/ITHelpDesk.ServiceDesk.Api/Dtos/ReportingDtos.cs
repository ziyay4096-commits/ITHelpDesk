using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record DashboardOverviewDto
{
    public int TotalTickets { get; init; }
    public int OpenTickets { get; init; }
    public int TicketsCreatedLast24h { get; init; }
    public int TicketsResolvedLast24h { get; init; }
    public double? AverageResolutionHours { get; init; }
    public IReadOnlyDictionary<string, int> TicketsByStatus { get; init; } = new Dictionary<string, int>();
}

public record SlaSummaryDto
{
    public int ActiveSlas { get; init; }
    public int BreachesLast24h { get; init; }
    public int BreachesLast7d { get; init; }
    public double? AverageResponseMinutes { get; init; }
    public double? AverageResolutionMinutes { get; init; }
}

public record AgentHealthSummaryDto
{
    public int KnownAgents { get; init; }
    public int OnlineAgents { get; init; }
    public int OfflineAgents { get; init; }
    public int PendingCommands { get; init; }
    public int InProgressCommands { get; init; }
    public int FailedCommands { get; init; }
    public int LogsLast24h { get; init; }
    public int ActiveAlerts { get; init; }
    public int AgentsWithPolicy { get; init; }
}

public record DashboardSummaryDto
{
    public DashboardOverviewDto TicketOverview { get; init; } = new();
    public AgentHealthSummaryDto AgentHealth { get; init; } = new();
}

