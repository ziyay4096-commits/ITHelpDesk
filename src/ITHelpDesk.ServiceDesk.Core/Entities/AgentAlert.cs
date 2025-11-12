using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class AgentAlert
{
    public long AgentAlertId { get; set; }
    public long AgentDeviceId { get; set; }
    public AgentDevice AgentDevice { get; set; } = default!;

    public string AlertType { get; set; } = default!;
    public string Severity { get; set; } = "Info";
    public string? MetricName { get; set; }
    public decimal? MetricValue { get; set; }
    public decimal? Threshold { get; set; }
    public string Message { get; set; } = default!;
    public DateTime CreatedUtc { get; set; }
    public DateTime? ResolvedUtc { get; set; }
    public string? ResolutionNotes { get; set; }
}

