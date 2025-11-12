using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class HeartbeatEvent
{
    public long Id { get; set; }
    public long KartId { get; set; }
    public DateTime TsUtc { get; set; }
}

