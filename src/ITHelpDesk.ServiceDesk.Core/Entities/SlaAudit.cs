using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class SlaAudit
{
    public long SlaAuditId { get; set; }
    public int SlaId { get; set; }
    public int ChangedByUserId { get; set; }
    public string ChangeType { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTime CreatedUtc { get; set; }

    public Sla Sla { get; set; } = null!;
}

