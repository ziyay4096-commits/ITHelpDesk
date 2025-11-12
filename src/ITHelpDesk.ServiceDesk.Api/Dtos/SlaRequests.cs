using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record CreateSlaRequest
{
    [Required]
    [MaxLength(150)]
    public string Name { get; init; } = null!;

    [MaxLength(400)]
    public string? Description { get; init; }

    [MaxLength(20)]
    public string? Priority { get; init; }

    [Range(1, int.MaxValue)]
    public int? TargetResponseMin { get; init; }

    [Range(1, int.MaxValue)]
    public int? TargetResolutionMin { get; init; }

    public int? CalendarId { get; init; }
    public int? CreatedByUserId { get; init; }
}

public record UpdateSlaRequest : CreateSlaRequest
{
    public int UpdatedByUserId { get; init; }
}

public record SlaApprovalActionRequest
{
    [Required]
    public int UserId { get; init; }
    public string? Notes { get; init; }
}

public record CreateCalendarRequest
{
    [Required]
    [MaxLength(150)]
    public string Name { get; init; } = null!;

    [Required]
    [MaxLength(100)]
    public string TimeZoneId { get; init; } = null!;

    public string? BusinessHours { get; init; }

    public IReadOnlyList<CreateHolidayRequest> Holidays { get; init; } = Array.Empty<CreateHolidayRequest>();
}

public record CreateHolidayRequest
{
    [Required]
    public DateTime HolidayDate { get; init; }

    [Required]
    [MaxLength(150)]
    public string Name { get; init; } = null!;

    public bool IsFullDay { get; init; } = true;
    public int? StartTimeMinutes { get; init; }
    public int? DurationMinutes { get; init; }
}

