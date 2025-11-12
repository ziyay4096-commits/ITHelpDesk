using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Options;

public class TelemetryOptions
{
    public IList<string> AllowedMetricNames { get; set; } = new List<string>();
    public bool AllowUnknownMetrics { get; set; } = true;
    public bool IgnoreDuplicateMetrics { get; set; } = true;
    public int HeartbeatMinIntervalSeconds { get; set; } = 5;
    public IDictionary<string, decimal> AlertThresholds { get; set; } = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
    public AlertNotificationOptions AlertNotifications { get; set; } = new();
}

