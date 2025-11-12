using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Services;
using ITHelpDesk.ServiceDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Services;

public class SlaService : ISlaService
{
    private readonly ServiceDeskDbContext _context;

    public SlaService(ServiceDeskDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Sla>> GetSlasAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Slas
            .AsNoTracking()
            .Include(s => s.Calendar)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Sla?> GetSlaAsync(int slaId, CancellationToken cancellationToken = default)
    {
        return await _context.Slas
            .AsNoTracking()
            .Include(s => s.Calendar)
            .Include(s => s.AuditLog.OrderByDescending(a => a.CreatedUtc))
            .FirstOrDefaultAsync(s => s.SlaId == slaId, cancellationToken);
    }

    public async Task<Sla> CreateSlaAsync(Sla sla, CancellationToken cancellationToken = default)
    {
        if (sla is null)
        {
            throw new ArgumentNullException(nameof(sla));
        }

        var utcNow = DateTime.UtcNow;
        sla.Status = SlaStatus.Draft;
        sla.IsActive = false;
        sla.ApprovedByUserId = null;
        sla.ApprovedUtc = null;
        sla.CreatedUtc = utcNow;
        sla.UpdatedUtc = utcNow;

        await _context.Slas.AddAsync(sla, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return sla;
    }

    public async Task<Sla> UpdateSlaAsync(int slaId, Sla updated, int userId, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Slas.FirstOrDefaultAsync(s => s.SlaId == slaId, cancellationToken);
        if (existing is null)
        {
            throw new InvalidOperationException($"SLA {slaId} bulunamadı.");
        }

        if (existing.Status is SlaStatus.PendingApproval or SlaStatus.Approved)
        {
            throw new InvalidOperationException("Approved or pending SLAs cannot be edited. Create a new version instead.");
        }

        existing.Name = updated.Name;
        existing.Description = updated.Description;
        existing.Priority = updated.Priority;
        existing.TargetResponseMin = updated.TargetResponseMin;
        existing.TargetResolutionMin = updated.TargetResolutionMin;
        existing.CalendarId = updated.CalendarId;
        existing.UpdatedUtc = DateTime.UtcNow;
        existing.Status = SlaStatus.Draft;
        existing.IsActive = false;

        await _context.SaveChangesAsync(cancellationToken);
        await AddAuditAsync(existing.SlaId, userId, "Updated", null, cancellationToken);
        return existing;
    }

    public async Task<Sla> SubmitForApprovalAsync(int slaId, int userId, string? notes, CancellationToken cancellationToken = default)
    {
        var sla = await _context.Slas.FirstOrDefaultAsync(s => s.SlaId == slaId, cancellationToken)
                  ?? throw new InvalidOperationException($"SLA {slaId} bulunamadı.");

        if (sla.Status != SlaStatus.Draft && sla.Status != SlaStatus.Rejected)
        {
            throw new InvalidOperationException("Only draft or rejected SLAs can be submitted for approval.");
        }

        sla.Status = SlaStatus.PendingApproval;
        sla.IsActive = false;
        sla.UpdatedUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        await AddAuditAsync(sla.SlaId, userId, "SubmittedForApproval", notes, cancellationToken);
        return sla;
    }

    public async Task<Sla> ApproveSlaAsync(int slaId, int approverUserId, string? notes, CancellationToken cancellationToken = default)
    {
        var sla = await _context.Slas.FirstOrDefaultAsync(s => s.SlaId == slaId, cancellationToken)
                  ?? throw new InvalidOperationException($"SLA {slaId} bulunamadı.");

        if (sla.Status != SlaStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only SLAs pending approval can be approved.");
        }

        sla.Status = SlaStatus.Approved;
        sla.IsActive = true;
        sla.ApprovedByUserId = approverUserId;
        sla.ApprovedUtc = DateTime.UtcNow;
        sla.UpdatedUtc = sla.ApprovedUtc.Value;

        await _context.SaveChangesAsync(cancellationToken);
        await AddAuditAsync(sla.SlaId, approverUserId, "Approved", notes, cancellationToken);
        return sla;
    }

    public async Task<Sla> RejectSlaAsync(int slaId, int approverUserId, string? notes, CancellationToken cancellationToken = default)
    {
        var sla = await _context.Slas.FirstOrDefaultAsync(s => s.SlaId == slaId, cancellationToken)
                  ?? throw new InvalidOperationException($"SLA {slaId} bulunamadı.");

        if (sla.Status != SlaStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only SLAs pending approval can be rejected.");
        }

        sla.Status = SlaStatus.Rejected;
        sla.IsActive = false;
        sla.ApprovedByUserId = approverUserId;
        sla.ApprovedUtc = DateTime.UtcNow;
        sla.UpdatedUtc = sla.ApprovedUtc.Value;

        await _context.SaveChangesAsync(cancellationToken);
        await AddAuditAsync(sla.SlaId, approverUserId, "Rejected", notes, cancellationToken);
        return sla;
    }

    public async Task<IReadOnlyList<SlaAudit>> GetSlaAuditAsync(int slaId, CancellationToken cancellationToken = default)
    {
        return await _context.SlaAudits
            .AsNoTracking()
            .Where(a => a.SlaId == slaId)
            .OrderByDescending(a => a.CreatedUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Calendar>> GetCalendarsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Calendars
            .AsNoTracking()
            .Include(c => c.Holidays.OrderBy(h => h.HolidayDate))
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Calendar> CreateCalendarAsync(Calendar calendar, IEnumerable<Holiday> holidays, CancellationToken cancellationToken = default)
    {
        if (calendar is null)
        {
            throw new ArgumentNullException(nameof(calendar));
        }

        var utcNow = DateTime.UtcNow;
        calendar.CreatedUtc = utcNow;
        calendar.UpdatedUtc = utcNow;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await _context.Calendars.AddAsync(calendar, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            foreach (var holiday in holidays)
            {
                holiday.CalendarId = calendar.CalendarId;
            }

            await _context.Holidays.AddRangeAsync(holidays, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return calendar;
    }

    private async Task AddAuditAsync(int slaId, int userId, string changeType, string? notes, CancellationToken cancellationToken)
    {
        var audit = new SlaAudit
        {
            SlaId = slaId,
            ChangedByUserId = userId,
            ChangeType = changeType,
            Notes = notes,
            CreatedUtc = DateTime.UtcNow
        };

        await _context.SlaAudits.AddAsync(audit, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }
}

