namespace ITHelpDesk.ServiceDesk.Core.Models;

public record PerfSampleModel
{
    public long KartId { get; init; }
    public DateTime TimestampUtc { get; init; }
    public decimal CpuPercent { get; init; }
    public decimal RamPercent { get; init; }
    public IDictionary<string, decimal> AdditionalMetrics { get; init; } = new Dictionary<string, decimal>();
}

