using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Core.Models;

public class DashboardOverviewModel
{
    public int TotalTickets { get; init; }
    public int OpenTickets { get; init; }
    public int TicketsCreatedLast24h { get; init; }
    public int TicketsResolvedLast24h { get; init; }
    public double? AverageResolutionHours { get; init; }
    public IReadOnlyDictionary<string, int> TicketsByStatus { get; init; } = new Dictionary<string, int>();
}

