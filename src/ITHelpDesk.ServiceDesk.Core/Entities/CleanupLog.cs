using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class CleanupLog
{
    public long CleanupLogId { get; set; }
    public string TaskName { get; set; } = default!;
    public DateTime StartedUtc { get; set; }
    public DateTime CompletedUtc { get; set; }
    public int RecordsAffected { get; set; }
    public string Status { get; set; } = "Success";
    public string? Details { get; set; }
}

