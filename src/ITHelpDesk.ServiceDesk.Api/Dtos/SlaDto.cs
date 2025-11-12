using System;

namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record SlaDto
{
    public int SlaId { get; init; }
    public string Name { get; init; } = null!;
    public string? Description { get; init; }
    public string? Priority { get; init; }
    public int? TargetResponseMin { get; init; }
    public int? TargetResolutionMin { get; init; }
    public int? CalendarId { get; init; }
    public string Status { get; init; } = null!;
    public bool IsActive { get; init; }
    public int? ApprovedByUserId { get; init; }
    public DateTime? ApprovedUtc { get; init; }
    public DateTime CreatedUtc { get; init; }
    public DateTime UpdatedUtc { get; init; }
    public CalendarDto? Calendar { get; init; }
    public IReadOnlyList<SlaAuditDto> Audit { get; init; } = Array.Empty<SlaAuditDto>();
}

public record CalendarDto
{
    public int CalendarId { get; init; }
    public string Name { get; init; } = null!;
    public string TimeZoneId { get; init; } = null!;
    public string? BusinessHours { get; init; }
    public IReadOnlyList<HolidayDto> Holidays { get; init; } = Array.Empty<HolidayDto>();
}

public record HolidayDto
{
    public int HolidayId { get; init; }
    public DateTime HolidayDate { get; init; }
    public string Name { get; init; } = null!;
    public bool IsFullDay { get; init; }
    public int? StartTimeMinutes { get; init; }
    public int? DurationMinutes { get; init; }
}

public record SlaAuditDto
{
    public long SlaAuditId { get; init; }
    public int ChangedByUserId { get; init; }
    public string ChangeType { get; init; } = null!;
    public string? Notes { get; init; }
    public DateTime CreatedUtc { get; init; }
}

