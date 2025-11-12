using ITHelpDesk.ServiceDesk.Core.Entities;

namespace ITHelpDesk.ServiceDesk.Core.Services;

public interface ISlaService
{
    Task<IReadOnlyList<Sla>> GetSlasAsync(CancellationToken cancellationToken = default);
    Task<Sla?> GetSlaAsync(int slaId, CancellationToken cancellationToken = default);
    Task<Sla> CreateSlaAsync(Sla sla, CancellationToken cancellationToken = default);
    Task<Sla> UpdateSlaAsync(int slaId, Sla updated, int userId, CancellationToken cancellationToken = default);
    Task<Sla> SubmitForApprovalAsync(int slaId, int userId, string? notes, CancellationToken cancellationToken = default);
    Task<Sla> ApproveSlaAsync(int slaId, int approverUserId, string? notes, CancellationToken cancellationToken = default);
    Task<Sla> RejectSlaAsync(int slaId, int approverUserId, string? notes, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SlaAudit>> GetSlaAuditAsync(int slaId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Calendar>> GetCalendarsAsync(CancellationToken cancellationToken = default);
    Task<Calendar> CreateCalendarAsync(Calendar calendar, IEnumerable<Holiday> holidays, CancellationToken cancellationToken = default);
}

