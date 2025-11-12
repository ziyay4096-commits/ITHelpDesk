using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record TicketTransitionRequest
{
    [Required]
    public int UserId { get; init; }

    [Required]
    [MaxLength(50)]
    public string TargetStatus { get; init; } = null!;

    [MaxLength(500)]
    public string? Reason { get; init; }

    [MaxLength(1000)]
    public string? Comment { get; init; }
}

