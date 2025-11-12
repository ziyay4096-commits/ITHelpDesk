using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class User
{
    public int UserId { get; set; }
    public string? ExternalId { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Department { get; set; }
    public string? PreferredLocale { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public ICollection<Ticket> RequestedTickets { get; set; } = new List<Ticket>();
    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();
    public ICollection<TicketHistory> HistoryEntries { get; set; } = new List<TicketHistory>();
    public ICollection<Worklog> Worklogs { get; set; } = new List<Worklog>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}

