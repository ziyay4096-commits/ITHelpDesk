namespace ITHelpDesk.ServiceDesk.Core.Models;

public class AgentPolicyModel
{
    public long AgentPolicyId { get; init; }
    public string Name { get; init; } = default!;
    public int HeartbeatIntervalSeconds { get; init; }
    public int PerformanceIntervalSeconds { get; init; }
    public int InventoryIntervalMinutes { get; init; }
    public string? ConfigurationJson { get; init; }
    public bool IsActive { get; init; }
    public string? Description { get; init; }
}

