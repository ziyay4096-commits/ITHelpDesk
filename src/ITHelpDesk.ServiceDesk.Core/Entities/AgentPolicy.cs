using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class AgentPolicy
{
    public long AgentPolicyId { get; set; }
    public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public int HeartbeatIntervalSeconds { get; set; } = 300;
    public int PerformanceIntervalSeconds { get; set; } = 60;
    public int InventoryIntervalMinutes { get; set; } = 60;
    public bool IsActive { get; set; } = true;
    public string? ConfigurationJson { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public ICollection<AgentDevice> AssignedDevices { get; set; } = new List<AgentDevice>();
}

