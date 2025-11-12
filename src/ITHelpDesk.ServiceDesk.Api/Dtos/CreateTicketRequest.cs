using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record CreateTicketRequest
{
[Required]
public string Title { get; init; } = null!;

public string? Description { get; init; }

[Required]
public int RequesterId { get; init; }

public int? OwnerTeamId { get; init; }
public int? AssignedUserId { get; init; }
public string? Priority { get; init; }
public string? Category { get; init; }
public string? Subcategory { get; init; }
public string? Source { get; init; }
public string? Impact { get; init; }
public string? Urgency { get; init; }
public string? Tags { get; init; }
public DateTime? DueUtc { get; init; }
public int? CreatedByUserId { get; init; }
}

