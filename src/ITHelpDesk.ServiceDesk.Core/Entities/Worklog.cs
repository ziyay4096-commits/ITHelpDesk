using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class Worklog
{
    public long WorklogId { get; set; }
    public long TicketId { get; set; }
    public int? UserId { get; set; }
    public int? TimeSpentMin { get; set; }
    public DateTime WorkDateUtc { get; set; }
    public string? EntryType { get; set; }
    public string? Notes { get; set; }
    public bool IsCustomerVisible { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public User? User { get; set; }
}

