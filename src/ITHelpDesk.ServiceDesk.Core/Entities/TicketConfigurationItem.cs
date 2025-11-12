namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class TicketConfigurationItem
{
    public long TicketId { get; set; }
    public long ConfigurationItemId { get; set; }
    public string? RelationshipType { get; set; }
    public DateTime LinkedUtc { get; set; }
    public int? LinkedByUserId { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public ConfigurationItem ConfigurationItem { get; set; } = null!;
    public User? LinkedBy { get; set; }
}

