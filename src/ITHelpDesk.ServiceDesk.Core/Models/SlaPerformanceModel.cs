namespace ITHelpDesk.ServiceDesk.Core.Models;

public class SlaPerformanceModel
{
    public int ActiveSlas { get; init; }
    public int BreachesLast24h { get; init; }
    public int BreachesLast7d { get; init; }
    public double? AverageResponseMinutes { get; init; }
    public double? AverageResolutionMinutes { get; init; }
}

