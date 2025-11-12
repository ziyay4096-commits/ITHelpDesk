using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record ConfigurationItemDto
{
    public long ConfigurationItemId { get; init; }
    public string CiKey { get; init; } = null!;
    public string Name { get; init; } = null!;
    public string CiType { get; init; } = null!;
    public string Status { get; init; } = null!;
    public string? Environment { get; init; }
    public int? OwnerTeamId { get; init; }
    public long? ParentCiId { get; init; }
    public string? Description { get; init; }
    public DateTime CreatedUtc { get; init; }
    public DateTime UpdatedUtc { get; init; }
}

public record ConfigurationItemDetailDto : ConfigurationItemDto
{
    public string? OwnerTeamName { get; init; }
    public IReadOnlyList<ConfigurationItemChildDto> Children { get; init; } = Array.Empty<ConfigurationItemChildDto>();
    public IReadOnlyList<TicketLinkDto> LinkedTickets { get; init; } = Array.Empty<TicketLinkDto>();
}

public record ConfigurationItemChildDto
{
    public long ConfigurationItemId { get; init; }
    public string Name { get; init; } = null!;
    public string CiType { get; init; } = null!;
    public string Status { get; init; } = null!;
}

public record TicketLinkDto
{
    public long TicketId { get; init; }
    public string TicketNumber { get; init; } = null!;
    public string Title { get; init; } = null!;
    public string? RelationshipType { get; init; }
    public DateTime LinkedUtc { get; init; }
}

public record CreateConfigurationItemRequest
{
    public string CiKey { get; init; } = null!;
    public string Name { get; init; } = null!;
    public string CiType { get; init; } = null!;
    public string Status { get; init; } = null!;
    public string? Environment { get; init; }
    public int? OwnerTeamId { get; init; }
    public long? ParentCiId { get; init; }
    public string? Description { get; init; }
    public long? CoreKartId { get; init; }
}

public record UpdateConfigurationItemRequest : CreateConfigurationItemRequest;

public record LinkTicketRequest
{
    public long TicketId { get; init; }
    public string? RelationshipType { get; init; }
    public int LinkedByUserId { get; init; }
}

