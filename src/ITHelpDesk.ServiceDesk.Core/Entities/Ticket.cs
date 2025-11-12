using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class Ticket
{
    public long TicketId { get; set; }
    public string TicketNumber { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public string Status { get; set; } = "New";
    public string Priority { get; set; } = "Medium";
    public string? Category { get; set; }
    public string? Subcategory { get; set; }
    public int RequesterId { get; set; }
    public int? OwnerTeamId { get; set; }
    public int? AssignedUserId { get; set; }
    public int? SlaId { get; set; }
    public DateTime? DueUtc { get; set; }
    public DateTime? FirstResponseUtc { get; set; }
    public DateTime? ResolvedUtc { get; set; }
    public DateTime? ClosedUtc { get; set; }
    public string? PendingReason { get; set; }
    public string? ResolutionSummary { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public string? Source { get; set; }
    public string? Impact { get; set; }
    public string? Urgency { get; set; }
    public string? Tags { get; set; }

    public User Requester { get; set; } = null!;
    public Team? OwnerTeam { get; set; }
    public User? AssignedUser { get; set; }
    public Sla? Sla { get; set; }

    public ICollection<TicketHistory> History { get; set; } = new List<TicketHistory>();
    public ICollection<Worklog> Worklogs { get; set; } = new List<Worklog>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
    public ICollection<TicketConfigurationItem> TicketConfigurationItems { get; set; } = new List<TicketConfigurationItem>();
    public ICollection<SlaBreach> SlaBreaches { get; set; } = new List<SlaBreach>();
}

