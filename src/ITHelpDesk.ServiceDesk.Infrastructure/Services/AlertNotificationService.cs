using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ITHelpDesk.ServiceDesk.Core.Models;
using ITHelpDesk.ServiceDesk.Core.Services;
using ITHelpDesk.ServiceDesk.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Services;

public class AlertNotificationService : IAlertNotificationService
{
    private readonly AlertNotificationOptions _options;
    private readonly ILogger<AlertNotificationService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public AlertNotificationService(
        IOptions<TelemetryOptions> telemetryOptions,
        ILogger<AlertNotificationService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _options = telemetryOptions.Value.AlertNotifications ?? new AlertNotificationOptions();
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    public Task NotifyAlertRaisedAsync(AlertNotificationModel model, CancellationToken cancellationToken = default)
        => NotifyAsync("AlertRaised", model, cancellationToken);

    public Task NotifyAlertResolvedAsync(AlertNotificationModel model, CancellationToken cancellationToken = default)
        => NotifyAsync("AlertResolved", model, cancellationToken);

    private async Task NotifyAsync(string eventType, AlertNotificationModel model, CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogDebug("Alert notification skipped (disabled). EventType: {EventType}, AlertId: {AlertId}", eventType, model.AlertId);
            return;
        }

        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        await Task.WhenAll(
            SendEmailAsync(eventType, model, cancellationToken),
            SendWebhooksAsync(eventType, model, cancellationToken));
    }

    private async Task SendEmailAsync(string eventType, AlertNotificationModel model, CancellationToken cancellationToken)
    {
        var emailOptions = _options.Email;
        if (!emailOptions.Enabled || string.IsNullOrWhiteSpace(emailOptions.SmtpHost) || string.IsNullOrWhiteSpace(emailOptions.From) || emailOptions.To.Count == 0)
        {
            _logger.LogDebug("Email notification skipped. Enabled={Enabled}, Host='{Host}', From='{From}', RecipientCount={Count}",
                emailOptions.Enabled, emailOptions.SmtpHost, emailOptions.From, emailOptions.To.Count);
            return;
        }

        using var message = new MailMessage
        {
            From = new MailAddress(emailOptions.From),
            Subject = $"{eventType}: {model.AgentHostname} - {model.MetricName ?? model.AlertType}",
            Body = BuildEmailBody(eventType, model),
            IsBodyHtml = false
        };

        foreach (var recipient in emailOptions.To.Where(r => !string.IsNullOrWhiteSpace(r)))
        {
            message.To.Add(recipient);
        }

        if (message.To.Count == 0)
        {
            _logger.LogWarning("Email notification skipped: no valid recipients for alert {AlertId}", model.AlertId);
            return;
        }

        using var client = new SmtpClient(emailOptions.SmtpHost, emailOptions.SmtpPort)
        {
            EnableSsl = emailOptions.EnableSsl
        };

        if (!string.IsNullOrWhiteSpace(emailOptions.Username) && emailOptions.Password is not null)
        {
            client.Credentials = new NetworkCredential(emailOptions.Username, emailOptions.Password);
        }

        try
        {
            await client.SendMailAsync(message);
            _logger.LogInformation("Alert email sent for alert {AlertId} to {Recipients}", model.AlertId, string.Join(", ", message.To.Select(a => a.Address)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send alert email for alert {AlertId}", model.AlertId);
        }
    }

    private async Task SendWebhooksAsync(string eventType, AlertNotificationModel model, CancellationToken cancellationToken)
    {
        if (_options.WebhookEndpoints.Count == 0)
        {
            return;
        }

        var payload = new
        {
            eventType,
            alert = model,
            generatedAtUtc = DateTime.UtcNow
        };

        var client = _httpClientFactory.CreateClient("AlertNotifications");

        foreach (var endpoint in _options.WebhookEndpoints.Where(e => !string.IsNullOrWhiteSpace(e)))
        {
            try
            {
                var json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");
                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = content };
                using var response = await client.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Alert webhook posted to {Endpoint} for alert {AlertId}", endpoint, model.AlertId);
                }
                else
                {
                    _logger.LogWarning("Alert webhook failed for {Endpoint}: {StatusCode}", endpoint, response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Alert webhook exception for {Endpoint}", endpoint);
            }
        }
    }

    private static string BuildEmailBody(string eventType, AlertNotificationModel model)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Event: {eventType}");
        builder.AppendLine($"Agent: {model.AgentHostname} (ID: {model.AgentDeviceId})");
        builder.AppendLine($"Alert ID: {model.AlertId}");
        builder.AppendLine($"Type: {model.AlertType}");
        builder.AppendLine($"Severity: {model.Severity}");

        if (!string.IsNullOrWhiteSpace(model.MetricName))
        {
            builder.AppendLine($"Metric: {model.MetricName}");
        }

        if (model.MetricValue.HasValue)
        {
            builder.AppendLine($"Metric Value: {model.MetricValue.Value}");
        }

        if (model.Threshold.HasValue)
        {
            builder.AppendLine($"Threshold: {model.Threshold.Value}");
        }

        builder.AppendLine($"Created (UTC): {model.CreatedUtc:O}");

        if (model.ResolvedUtc.HasValue)
        {
            builder.AppendLine($"Resolved (UTC): {model.ResolvedUtc.Value:O}");
        }

        if (!string.IsNullOrWhiteSpace(model.ResolutionNotes))
        {
            builder.AppendLine($"Notes: {model.ResolutionNotes}");
        }

        builder.AppendLine();
        builder.AppendLine("Message:");
        builder.AppendLine(model.Message);
        return builder.ToString();
    }
}


