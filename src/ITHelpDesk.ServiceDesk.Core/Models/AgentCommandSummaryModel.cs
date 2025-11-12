namespace ITHelpDesk.ServiceDesk.Core.Models;

public class AgentCommandSummaryModel
{
    public int Pending { get; init; }
    public int InProgress { get; init; }
    public int CompletedLast24h { get; init; }
    public int Failed { get; init; }
    public int Cancelled { get; init; }
    public int RetryableFailed { get; init; }
    public int Total { get; init; }
}

