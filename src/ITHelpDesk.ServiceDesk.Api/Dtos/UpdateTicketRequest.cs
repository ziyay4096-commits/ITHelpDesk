namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record UpdateTicketRequest
{
    public int UpdatedByUserId { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? Status { get; init; }
    public string? Priority { get; init; }
    public string? Category { get; init; }
    public string? Subcategory { get; init; }
    public int? OwnerTeamId { get; init; }
    public int? AssignedUserId { get; init; }
    public int? SlaId { get; init; }
    public DateTime? DueUtc { get; init; }
    public string? Impact { get; init; }
    public string? Urgency { get; init; }
    public string? Tags { get; init; }
}

