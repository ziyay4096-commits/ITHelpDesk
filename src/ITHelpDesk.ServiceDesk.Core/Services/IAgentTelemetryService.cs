using ITHelpDesk.ServiceDesk.Core.Models;

namespace ITHelpDesk.ServiceDesk.Core.Services;

public interface IAgentTelemetryService
{
    Task<AgentRegistrationResultModel> RegisterAgentAsync(AgentRegistrationModel registration, CancellationToken cancellationToken = default);
    Task IngestInventoryAsync(string payload, CancellationToken cancellationToken = default);
    Task RecordHeartbeatAsync(HeartbeatEventModel heartbeat, CancellationToken cancellationToken = default);
    Task RecordPerformanceAsync(PerfSampleModel sample, CancellationToken cancellationToken = default);
    Task RecordPerformanceBatchAsync(IReadOnlyCollection<PerfSampleModel> samples, CancellationToken cancellationToken = default);
    Task RecordAgentLogsAsync(IReadOnlyCollection<AgentLogModel> logs, CancellationToken cancellationToken = default);
    Task<AgentPolicyModel?> GetPolicyAsync(long kartId, CancellationToken cancellationToken = default);
}

