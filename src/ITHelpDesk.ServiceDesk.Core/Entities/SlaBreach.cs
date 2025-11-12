using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class SlaBreach
{
    public long SlaBreachId { get; set; }
    public long TicketId { get; set; }
    public int SlaId { get; set; }
    public string BreachType { get; set; } = null!;
    public DateTime TargetUtc { get; set; }
    public DateTime OccurredUtc { get; set; }
    public DateTime? NotifiedUtc { get; set; }
    public DateTime? ResolvedUtc { get; set; }
    public string? Notes { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public Sla Sla { get; set; } = null!;
}

