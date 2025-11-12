using System;

namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record AgentCommandDto
{
    public long AgentCommandId { get; init; }
    public long KartId { get; init; }
    public string CommandType { get; init; } = null!;
    public string Payload { get; init; } = null!;
    public string Status { get; init; } = null!;
    public DateTime CreatedUtc { get; init; }
    public DateTime? StartedUtc { get; init; }
    public DateTime? CompletedUtc { get; init; }
    public string? ResultJson { get; init; }
    public string? FailureReason { get; init; }
    public int? IssuedByUserId { get; init; }
    public int RetryCount { get; init; }
    public int MaxRetryCount { get; init; }
}

public record CreateAgentCommandRequest
{
    public long KartId { get; init; }
    public string CommandType { get; init; } = null!;
    public string Payload { get; init; } = null!;
    public int IssuedByUserId { get; init; }
}

public record AgentCommandSummaryDto
{
    public int Total { get; init; }
    public int Pending { get; init; }
    public int InProgress { get; init; }
    public int CompletedLast24h { get; init; }
    public int Failed { get; init; }
    public int RetryableFailed { get; init; }
    public int Cancelled { get; init; }
}

public record RetryFailedCommandsRequest
{
    public int MaxRetries { get; init; } = 0;
}

