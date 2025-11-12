using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class Holiday
{
    public int HolidayId { get; set; }
    public int CalendarId { get; set; }
    public DateTime HolidayDate { get; set; }
    public string Name { get; set; } = null!;
    public bool IsFullDay { get; set; }
    public int? StartTimeMinutes { get; set; }
    public int? DurationMinutes { get; set; }

    public Calendar Calendar { get; set; } = null!;
}

