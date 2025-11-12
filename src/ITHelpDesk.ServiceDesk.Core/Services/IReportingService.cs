using ITHelpDesk.ServiceDesk.Core.Models;

namespace ITHelpDesk.ServiceDesk.Core.Services;

public interface IReportingService
{
    Task<DashboardOverviewModel> GetTicketOverviewAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
    Task<SlaPerformanceModel> GetSlaSummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
    Task<AgentHealthReportModel> GetAgentHealthAsync(int lookbackMinutes, CancellationToken cancellationToken = default);
}

