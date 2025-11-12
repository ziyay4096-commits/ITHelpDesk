using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class AgentLog
{
    public long LogId { get; set; }
    public long KartId { get; set; }
    public string Level { get; set; } = null!;
    public string? Message { get; set; }
    public DateTime TimestampUtc { get; set; }
    public string? Machine { get; set; }
    public string? Source { get; set; }
    public string? Process { get; set; }
    public int? ThreadId { get; set; }
    public string? Exception { get; set; }
    public string? Properties { get; set; }
}

