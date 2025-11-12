using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Options;

public class AlertNotificationOptions
{
    public bool Enabled { get; set; } = false;
    public EmailNotificationOptions Email { get; set; } = new();
    public IList<string> WebhookEndpoints { get; set; } = new List<string>();
}

public class EmailNotificationOptions
{
    public bool Enabled { get; set; } = false;
    public string From { get; set; } = string.Empty;
    public IList<string> To { get; set; } = new List<string>();
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 25;
    public bool EnableSsl { get; set; } = false;
    public string? Username { get; set; }
    public string? Password { get; set; }
}


