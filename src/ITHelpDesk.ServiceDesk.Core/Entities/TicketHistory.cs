using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class TicketHistory
{
    public long TicketHistoryId { get; set; }
    public long TicketId { get; set; }
    public int? ChangedByUserId { get; set; }
    public string ChangeType { get; set; } = null!;
    public string? FieldName { get; set; }
    public string? FromValue { get; set; }
    public string? ToValue { get; set; }
    public DateTime CreatedUtc { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public User? ChangedBy { get; set; }
}

