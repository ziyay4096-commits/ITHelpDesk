namespace ITHelpDesk.ServiceDesk.Core.Models;

public record TicketQuery
{
    public string? Status { get; init; }
    public int? OwnerTeamId { get; init; }
    public int? AssignedUserId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;
    public string? Search { get; init; }

    public int NormalizedPage => Page < 1 ? 1 : Page;

    public int NormalizedPageSize => PageSize switch
    {
        < 1 => 25,
        > 200 => 200,
        _ => PageSize
    };
}

