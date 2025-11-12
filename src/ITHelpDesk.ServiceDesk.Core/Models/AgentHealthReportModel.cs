namespace ITHelpDesk.ServiceDesk.Core.Models;

public class AgentHealthReportModel
{
    public int KnownAgents { get; init; }
    public int OnlineAgents { get; init; }
    public int OfflineAgents { get; init; }
    public int PendingCommands { get; init; }
    public int InProgressCommands { get; init; }
    public int FailedCommands { get; init; }
    public int LogsLast24h { get; init; }
    public int ActiveAlerts { get; init; }
    public int AgentsWithPolicy { get; init; }
}

