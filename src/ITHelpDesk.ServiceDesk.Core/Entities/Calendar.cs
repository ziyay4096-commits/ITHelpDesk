using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class Calendar
{
    public int CalendarId { get; set; }
    public string Name { get; set; } = null!;
    public string TimeZoneId { get; set; } = null!;
    public string? BusinessHours { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public ICollection<Holiday> Holidays { get; set; } = new List<Holiday>();
    public ICollection<Sla> Slas { get; set; } = new List<Sla>();
}

