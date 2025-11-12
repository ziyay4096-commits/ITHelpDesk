using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class AgentDevice
{
    public long AgentDeviceId { get; set; }
    public string? ExternalId { get; set; }
    public string Hostname { get; set; } = default!;
    public string? MachineName { get; set; }
    public string? OperatingSystem { get; set; }
    public string? OsVersion { get; set; }
    public string? Environment { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public DateTime? LastSeenUtc { get; set; }

    public long? AgentPolicyId { get; set; }
    public AgentPolicy? AssignedPolicy { get; set; }

    public ICollection<AgentRuntime> AgentRuntimes { get; set; } = new List<AgentRuntime>();
    public ICollection<AgentAlert> Alerts { get; set; } = new List<AgentAlert>();
    public ICollection<AgentCommand> Commands { get; set; } = new List<AgentCommand>();
}

