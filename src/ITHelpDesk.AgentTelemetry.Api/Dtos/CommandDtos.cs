using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.AgentTelemetry.Api.Dtos;

public record CommandLeaseRequest
{
    [Required]
    public long KartId { get; init; }

    [Range(1, 20)]
    public int MaxCommands { get; init; } = 5;
}

public record CommandLeaseItem
{
    public long AgentCommandId { get; init; }
    public string CommandType { get; init; } = null!;
    public string Payload { get; init; } = null!;
    public Guid LeaseToken { get; init; }
}

public record CommandResultRequest
{
    [Required]
    public long AgentCommandId { get; init; }

    [Required]
    public Guid LeaseToken { get; init; }

    public string? ResultJson { get; init; }
    public string? FailureReason { get; init; }
}

