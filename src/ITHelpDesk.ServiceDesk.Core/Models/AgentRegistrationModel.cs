using System;

namespace ITHelpDesk.ServiceDesk.Core.Models;

public class AgentRegistrationModel
{
    public string Hostname { get; init; } = default!;
    public string? ExternalId { get; init; }
    public string? MachineName { get; init; }
    public string? OperatingSystem { get; init; }
    public string? OsVersion { get; init; }
    public string? Environment { get; init; }
    public string AgentVersion { get; init; } = default!;
    public string? OperatingUser { get; init; }
    public string? IpAddress { get; init; }
    public string? MacAddress { get; init; }
    public string? PolicyVersion { get; init; }
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
}

