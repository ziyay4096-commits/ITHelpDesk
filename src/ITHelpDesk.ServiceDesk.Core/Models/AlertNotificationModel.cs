using System;

namespace ITHelpDesk.ServiceDesk.Core.Models;

public class AlertNotificationModel
{
    public long AlertId { get; init; }
    public long AgentDeviceId { get; init; }
    public string AgentHostname { get; init; } = string.Empty;
    public string AlertType { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty;
    public string? MetricName { get; init; }
    public decimal? MetricValue { get; init; }
    public decimal? Threshold { get; init; }
    public string Message { get; init; } = string.Empty;
    public DateTime CreatedUtc { get; init; }
    public DateTime? ResolvedUtc { get; init; }
    public string? ResolutionNotes { get; init; }
}


