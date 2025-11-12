namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record TicketDetailDto
{
    public long TicketId { get; init; }
    public string TicketNumber { get; init; } = null!;
    public string Title { get; init; } = null!;
    public string? Description { get; init; }
    public string Status { get; init; } = null!;
    public string Priority { get; init; } = null!;
    public string? Category { get; init; }
    public string? Subcategory { get; init; }
    public string Requester { get; init; } = null!;
    public string? OwnerTeam { get; init; }
    public string? AssignedUser { get; init; }
    public DateTime CreatedUtc { get; init; }
    public DateTime UpdatedUtc { get; init; }
    public DateTime? DueUtc { get; init; }
    public DateTime? FirstResponseUtc { get; init; }
    public DateTime? ResolvedUtc { get; init; }
    public DateTime? ClosedUtc { get; init; }
    public string? PendingReason { get; init; }
    public string? ResolutionSummary { get; init; }
    public string? Impact { get; init; }
    public string? Urgency { get; init; }
    public string? Tags { get; init; }
    public IReadOnlyList<WorklogDto> Worklogs { get; init; } = Array.Empty<WorklogDto>();
    public IReadOnlyList<TicketHistoryDto> History { get; init; } = Array.Empty<TicketHistoryDto>();
}

public record WorklogDto
{
    public long WorklogId { get; init; }
    public string? User { get; init; }
    public int? TimeSpentMin { get; init; }
    public DateTime WorkDateUtc { get; init; }
    public string? EntryType { get; init; }
    public string? Notes { get; init; }
    public bool IsCustomerVisible { get; init; }
}

public record TicketHistoryDto
{
    public long TicketHistoryId { get; init; }
    public string ChangeType { get; init; } = null!;
    public string? FieldName { get; init; }
    public string? FromValue { get; init; }
    public string? ToValue { get; init; }
    public string? ChangedBy { get; init; }
    public DateTime CreatedUtc { get; init; }
}

