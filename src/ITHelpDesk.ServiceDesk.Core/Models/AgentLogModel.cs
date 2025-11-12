namespace ITHelpDesk.ServiceDesk.Core.Models;

public record AgentLogModel
{
    public long KartId { get; init; }
    public string Level { get; init; } = null!;
    public string? Message { get; init; }
    public DateTime TimestampUtc { get; init; }
    public string? Machine { get; init; }
    public string? Source { get; init; }
    public string? Process { get; init; }
    public int? ThreadId { get; init; }
    public string? Exception { get; init; }
    public string? Properties { get; init; }
}

