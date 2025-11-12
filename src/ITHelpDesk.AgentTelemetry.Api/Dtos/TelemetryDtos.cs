using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.AgentTelemetry.Api.Dtos;

public record InventoryIngestRequest
{
    [Required]
    public string Payload { get; init; } = null!;
}

public record HeartbeatRequest
{
    [Required]
    public long KartId { get; init; }

    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
}

public record PerfSampleRequest
{
    [Required]
    public long KartId { get; init; }

    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;

    [Range(0, 100)]
    public decimal CpuPercent { get; init; }

    [Range(0, 100)]
    public decimal RamPercent { get; init; }

    public IDictionary<string, decimal> Metrics { get; init; } = new Dictionary<string, decimal>();
}

public record AgentLogRequest
{
    [Required]
    public long KartId { get; init; }

    [Required]
    public string Level { get; init; } = null!;

    public string? Message { get; init; }

    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public string? Machine { get; init; }
    public string? Source { get; init; }
    public string? Process { get; init; }
    public int? ThreadId { get; init; }
    public string? Exception { get; init; }
    public string? Properties { get; init; }
}

public record AgentLogBatchRequest
{
    [Required]
    public IReadOnlyCollection<AgentLogRequest> Logs { get; init; } = Array.Empty<AgentLogRequest>();
}

public record PerfBatchRequest
{
    [Required]
    public IReadOnlyCollection<PerfSampleRequest> Samples { get; init; } = Array.Empty<PerfSampleRequest>();
}

public record AgentRegistrationRequest
{
    [Required]
    public string Hostname { get; init; } = null!;

    [Required]
    public string AgentVersion { get; init; } = null!;

    public string? ExternalId { get; init; }
    public string? MachineName { get; init; }
    public string? OperatingSystem { get; init; }
    public string? OsVersion { get; init; }
    public string? Environment { get; init; }
    public string? OperatingUser { get; init; }
    public string? IpAddress { get; init; }
    public string? MacAddress { get; init; }
    public string? PolicyVersion { get; init; }
}

public record AgentPolicyResponse
{
    public long AgentPolicyId { get; init; }
    public string Name { get; init; } = null!;
    public string? Description { get; init; }
    public int HeartbeatIntervalSeconds { get; init; }
    public int PerformanceIntervalSeconds { get; init; }
    public int InventoryIntervalMinutes { get; init; }
    public string? ConfigurationJson { get; init; }
}

public record AgentRegistrationResponse
{
    public long KartId { get; init; }
    public AgentPolicyResponse? Policy { get; init; }
}

