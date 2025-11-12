using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class ConfigurationItem
{
    public long ConfigurationItemId { get; set; }
    public string CiKey { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string CiType { get; set; } = null!;
    public string Status { get; set; } = null!;
    public string? Environment { get; set; }
    public int? OwnerTeamId { get; set; }
    public long? CoreKartId { get; set; }
    public long? ParentCiId { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public Team? OwnerTeam { get; set; }
    public ConfigurationItem? Parent { get; set; }
    public ICollection<ConfigurationItem> Children { get; set; } = new List<ConfigurationItem>();
    public ICollection<TicketConfigurationItem> TicketLinks { get; set; } = new List<TicketConfigurationItem>();
}

