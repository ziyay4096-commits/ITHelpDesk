using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class Sla
{
    public int SlaId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string? Priority { get; set; }
    public int? TargetResponseMin { get; set; }
    public int? TargetResolutionMin { get; set; }
    public int? CalendarId { get; set; }
    public string Status { get; set; } = SlaStatus.Draft;
    public bool IsActive { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedUtc { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public Calendar? Calendar { get; set; }
    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    public ICollection<SlaBreach> Breaches { get; set; } = new List<SlaBreach>();
    public ICollection<SlaAudit> AuditLog { get; set; } = new List<SlaAudit>();
}

