using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class AgentRuntime
{
    public long AgentRuntimeId { get; set; }
    public long AgentDeviceId { get; set; }
    public AgentDevice AgentDevice { get; set; } = default!;

    public string AgentVersion { get; set; } = default!;
    public string? OperatingUser { get; set; }
    public string? IpAddress { get; set; }
    public string? MacAddress { get; set; }
    public string? PolicyVersion { get; set; }
    public DateTime RegisteredUtc { get; set; }
    public DateTime LastCheckInUtc { get; set; }
}

