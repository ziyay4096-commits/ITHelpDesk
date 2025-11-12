namespace ITHelpDesk.ServiceDesk.Core.Models;

public record TicketTransitionModel
{
    public string TargetStatus { get; init; } = null!;
    public int UserId { get; init; }
    public string? Reason { get; init; }
    public string? Comment { get; init; }
}

