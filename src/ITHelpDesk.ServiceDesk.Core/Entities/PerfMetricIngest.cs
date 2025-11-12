using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class PerfMetricIngest
{
    public long Id { get; set; }
    public long KartId { get; set; }
    public string MetricName { get; set; } = null!;
    public decimal MetricValue { get; set; }
    public DateTime TsUtc { get; set; }
}

