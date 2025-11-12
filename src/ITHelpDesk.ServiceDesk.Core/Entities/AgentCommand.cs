using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class AgentCommand
{
    public long AgentCommandId { get; set; }
    public long KartId { get; set; }
    public AgentDevice? AgentDevice { get; set; }
    public string CommandType { get; set; } = null!;
    public string Payload { get; set; } = null!;
    public string Status { get; set; } = AgentCommandStatus.Pending;
    public DateTime CreatedUtc { get; set; }
    public DateTime? StartedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public string? ResultJson { get; set; }
    public string? FailureReason { get; set; }
    public int? IssuedByUserId { get; set; }
    public Guid LeaseToken { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetryCount { get; set; } = 3;
}

