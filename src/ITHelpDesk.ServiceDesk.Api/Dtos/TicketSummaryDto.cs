namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record TicketSummaryDto
{
    public long TicketId { get; init; }
    public string TicketNumber { get; init; } = null!;
    public string Title { get; init; } = null!;
    public string Status { get; init; } = null!;
    public string Priority { get; init; } = null!;
    public string? OwnerTeam { get; init; }
    public string Requester { get; init; } = null!;
    public DateTime CreatedUtc { get; init; }
    public DateTime UpdatedUtc { get; init; }
    public DateTime? DueUtc { get; init; }
}

