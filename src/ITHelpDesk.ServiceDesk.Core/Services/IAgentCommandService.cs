using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Models;

namespace ITHelpDesk.ServiceDesk.Core.Services;

public interface IAgentCommandService
{
    Task<AgentCommand> QueueCommandAsync(AgentCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AgentCommand>> GetCommandsAsync(long kartId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AgentCommand>> LeasePendingCommandsAsync(long kartId, int maxCount, CancellationToken cancellationToken = default);
    Task<AgentCommand?> GetCommandAsync(long commandId, CancellationToken cancellationToken = default);
    Task<AgentCommand> CompleteCommandAsync(long commandId, Guid leaseToken, string? resultJson, CancellationToken cancellationToken = default);
    Task<AgentCommand> FailCommandAsync(long commandId, Guid leaseToken, string failureReason, CancellationToken cancellationToken = default);
    Task<AgentCommand> CancelCommandAsync(long commandId, CancellationToken cancellationToken = default);
    Task<AgentCommand> RetryCommandAsync(long commandId, CancellationToken cancellationToken = default);
    Task<int> RetryFailedCommandsAsync(int maxRetries, CancellationToken cancellationToken = default);
    Task<int> ReleaseStaleCommandsAsync(TimeSpan staleThreshold, CancellationToken cancellationToken = default);
    Task<AgentCommandSummaryModel> GetQueueSummaryAsync(CancellationToken cancellationToken = default);
}

