using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record AddWorklogRequest
{
    [Required]
    public int UserId { get; init; }

    public int? TimeSpentMin { get; init; }
    public DateTime? WorkDateUtc { get; init; }
    public string? EntryType { get; init; }
    public string? Notes { get; init; }
    public bool IsCustomerVisible { get; init; }
}

