using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class Team
{
    public int TeamId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}

