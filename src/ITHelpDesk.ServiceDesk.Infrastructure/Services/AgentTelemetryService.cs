using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Models;
using ITHelpDesk.ServiceDesk.Core.Services;
using ITHelpDesk.ServiceDesk.Infrastructure.Data;
using ITHelpDesk.ServiceDesk.Infrastructure.Options;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Services;

public class AgentTelemetryService : IAgentTelemetryService
{
    private readonly ServiceDeskDbContext _context;
    private readonly TelemetryOptions _options;
    private readonly IAlertNotificationService _alertNotifier;
    private readonly ILogger<AgentTelemetryService> _logger;

    public AgentTelemetryService(
        ServiceDeskDbContext context,
        IOptions<TelemetryOptions> options,
        ILogger<AgentTelemetryService> logger,
        IAlertNotificationService alertNotifier)
    {
        _context = context;
        _options = options.Value;
        _logger = logger;
        _alertNotifier = alertNotifier;
    }

    public async Task<AgentRegistrationResultModel> RegisterAgentAsync(AgentRegistrationModel registration, CancellationToken cancellationToken = default)
    {
        if (registration is null)
        {
            throw new ArgumentNullException(nameof(registration));
        }

        if (string.IsNullOrWhiteSpace(registration.Hostname))
        {
            throw new ArgumentException("Hostname is required.", nameof(registration.Hostname));
        }

        if (string.IsNullOrWhiteSpace(registration.AgentVersion))
        {
            throw new ArgumentException("AgentVersion is required.", nameof(registration.AgentVersion));
        }

        var normalizedHostname = registration.Hostname.Trim();
        var now = registration.TimestampUtc == default ? DateTime.UtcNow : registration.TimestampUtc;

        AgentDevice? device = null;

        if (!string.IsNullOrWhiteSpace(registration.ExternalId))
        {
            var externalId = registration.ExternalId.Trim();
            device = await _context.AgentDevices
                .Include(d => d.AssignedPolicy)
                .FirstOrDefaultAsync(d => d.ExternalId == externalId, cancellationToken);
        }

        device ??= await _context.AgentDevices
            .Include(d => d.AssignedPolicy)
            .FirstOrDefaultAsync(d => d.Hostname == normalizedHostname, cancellationToken);

        if (device is null)
        {
            device = new AgentDevice
            {
                ExternalId = registration.ExternalId?.Trim(),
                Hostname = normalizedHostname,
                MachineName = registration.MachineName?.Trim(),
                OperatingSystem = registration.OperatingSystem?.Trim(),
                OsVersion = registration.OsVersion?.Trim(),
                Environment = registration.Environment?.Trim(),
                CreatedUtc = now,
                UpdatedUtc = now,
                LastSeenUtc = now,
                IsActive = true
            };

            await _context.AgentDevices.AddAsync(device, cancellationToken);
        }
        else
        {
            device.MachineName = registration.MachineName ?? device.MachineName;
            device.OperatingSystem = registration.OperatingSystem ?? device.OperatingSystem;
            device.OsVersion = registration.OsVersion ?? device.OsVersion;
            device.Environment = registration.Environment ?? device.Environment;
            device.ExternalId ??= registration.ExternalId;
            device.LastSeenUtc = now;
            device.UpdatedUtc = now;
            device.IsActive = true;
        }

        var runtime = new AgentRuntime
        {
            AgentDevice = device,
            AgentVersion = registration.AgentVersion,
            OperatingUser = registration.OperatingUser,
            IpAddress = registration.IpAddress,
            MacAddress = registration.MacAddress,
            PolicyVersion = registration.PolicyVersion,
            RegisteredUtc = now,
            LastCheckInUtc = now
        };

        await _context.AgentRuntimes.AddAsync(runtime, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var policy = device.AssignedPolicy;
        if (policy is null)
        {
            policy = await _context.AgentPolicies
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.AgentPolicyId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new AgentRegistrationResultModel
        {
            KartId = device.AgentDeviceId,
            Policy = policy is null ? null : MapPolicyModel(policy)
        };
    }

    public async Task IngestInventoryAsync(string payload, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            throw new ArgumentException("Payload cannot be empty", nameof(payload));
        }

        var parameter = new SqlParameter("@Payload", SqlDbType.NVarChar)
        {
            Value = payload
        };

        await _context.Database.ExecuteSqlRawAsync("EXEC inv.sp_ApplyInventoryPayload @Payload", new[] { parameter }, cancellationToken);
    }

    public async Task RecordHeartbeatAsync(HeartbeatEventModel heartbeat, CancellationToken cancellationToken = default)
    {
        var timestamp = heartbeat.TimestampUtc == default ? DateTime.UtcNow : heartbeat.TimestampUtc;

        await UpdateDeviceLastSeenAsync(heartbeat.KartId, timestamp, cancellationToken);

        if (_options.HeartbeatMinIntervalSeconds > 0)
        {
            var lastHeartbeat = await _context.HeartbeatEvents
                .AsNoTracking()
                .Where(h => h.KartId == heartbeat.KartId)
                .OrderByDescending(h => h.TsUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (lastHeartbeat != null)
            {
                var delta = timestamp - lastHeartbeat.TsUtc;
                if (delta.TotalSeconds < _options.HeartbeatMinIntervalSeconds)
                {
                    _logger.LogDebug("Heartbeat ignored for KartId {KartId}; interval {IntervalSeconds}s is below minimum {MinSeconds}s", heartbeat.KartId, delta.TotalSeconds, _options.HeartbeatMinIntervalSeconds);
                    return;
                }

                var toleranceSeconds = _options.HeartbeatMinIntervalSeconds * 6;
                if (toleranceSeconds > 0 && delta.TotalSeconds > toleranceSeconds)
                {
                    _logger.LogWarning("Heartbeat delay for KartId {KartId}: {DeltaSeconds}s since last heartbeat.", heartbeat.KartId, delta.TotalSeconds);
                }
            }
        }

        var entity = new HeartbeatEvent
        {
            KartId = heartbeat.KartId,
            TsUtc = timestamp
        };

        await _context.HeartbeatEvents.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordPerformanceAsync(PerfSampleModel sample, CancellationToken cancellationToken = default)
    {
        ValidatePercentage(sample.CpuPercent, nameof(sample.CpuPercent));
        ValidatePercentage(sample.RamPercent, nameof(sample.RamPercent));

        var timestamp = sample.TimestampUtc == default ? DateTime.UtcNow : sample.TimestampUtc;

        await UpdateDeviceLastSeenAsync(sample.KartId, timestamp, cancellationToken);

        var metrics = new List<PerfMetricIngest>
        {
            CreateMetric(sample.KartId, "CPUPercent", sample.CpuPercent, timestamp),
            CreateMetric(sample.KartId, "RAMPercent", sample.RamPercent, timestamp)
        };

        var additionalMetrics = sample.AdditionalMetrics ?? new Dictionary<string, decimal>();

        foreach (var kvp in additionalMetrics)
        {
            ValidateMetricName(kvp.Key);
            metrics.Add(CreateMetric(sample.KartId, kvp.Key, kvp.Value, timestamp));
        }

        var filteredMetrics = new List<PerfMetricIngest>();
        foreach (var metric in metrics)
        {
            if (_options.IgnoreDuplicateMetrics)
            {
                var exists = await _context.PerfMetricIngest
                    .AsNoTracking()
                    .AnyAsync(m => m.KartId == metric.KartId && m.MetricName == metric.MetricName && m.TsUtc == metric.TsUtc, cancellationToken);

                if (exists)
                {
                    _logger.LogDebug("Duplicate metric ignored ({KartId}, {Metric}, {Timestamp})", metric.KartId, metric.MetricName, metric.TsUtc);
                    continue;
                }
            }

            filteredMetrics.Add(metric);
        }

        if (filteredMetrics.Count == 0)
        {
            return;
        }

        await UpdateDeviceLastSeenAsync(sample.KartId, timestamp, cancellationToken);
        var alertResult = await ProcessMetricAlertsAsync(sample.KartId, filteredMetrics, cancellationToken);

        await _context.PerfMetricIngest.AddRangeAsync(filteredMetrics, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        if (alertResult.HasChanges && _alertNotifier is not null)
        {
            await NotifyAlertChangesAsync(alertResult, cancellationToken);
        }
    }

    public async Task RecordPerformanceBatchAsync(IReadOnlyCollection<PerfSampleModel> samples, CancellationToken cancellationToken = default)
    {
        if (samples is null)
        {
            throw new ArgumentNullException(nameof(samples));
        }

        foreach (var sample in samples)
        {
            await RecordPerformanceAsync(sample, cancellationToken);
        }
    }

    public async Task RecordAgentLogsAsync(IReadOnlyCollection<AgentLogModel> logs, CancellationToken cancellationToken = default)
    {
        if (logs.Count == 0)
        {
            return;
        }

        var entities = logs.Select(log => new AgentLog
        {
            KartId = log.KartId,
            Level = log.Level,
            Message = log.Message,
            TimestampUtc = log.TimestampUtc == default ? DateTime.UtcNow : log.TimestampUtc,
            Machine = log.Machine,
            Source = log.Source,
            Process = log.Process,
            ThreadId = log.ThreadId,
            Exception = log.Exception,
            Properties = log.Properties
        }).ToList();

        if (_options.IgnoreDuplicateMetrics)
        {
            entities = await FilterDuplicateLogsAsync(entities, cancellationToken);
            if (entities.Count == 0)
            {
                return;
            }
        }

        await _context.AgentLogs.AddRangeAsync(entities, cancellationToken);

        var latestByAgent = entities
            .GroupBy(e => e.KartId)
            .ToDictionary(g => g.Key, g => g.Max(e => e.TimestampUtc));

        await UpdateDeviceLastSeenAsync(latestByAgent, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<AgentPolicyModel?> GetPolicyAsync(long kartId, CancellationToken cancellationToken = default)
    {
        var device = await _context.AgentDevices
            .Include(d => d.AssignedPolicy)
            .FirstOrDefaultAsync(d => d.AgentDeviceId == kartId, cancellationToken);

        if (device is null)
        {
            return null;
        }

        if (device.AssignedPolicy != null)
        {
            return MapPolicyModel(device.AssignedPolicy);
        }

        var policy = await _context.AgentPolicies
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.AgentPolicyId)
            .FirstOrDefaultAsync(cancellationToken);

        return policy is null ? null : MapPolicyModel(policy);
    }

    private PerfMetricIngest CreateMetric(long kartId, string name, decimal value, DateTime timestamp)
    {
        ValidateMetricName(name);
        return new PerfMetricIngest
        {
            KartId = kartId,
            MetricName = name,
            MetricValue = value,
            TsUtc = timestamp
        };
    }

    private void ValidatePercentage(decimal value, string parameterName)
    {
        if (value < 0 || value > 100)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "Percentage must be between 0 and 100.");
        }
    }

    private void ValidateMetricName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Metric name cannot be empty", nameof(name));
        }

        if (name.Length > 100)
        {
            throw new ArgumentException($"Metric name '{name}' exceeds 100 characters", nameof(name));
        }

        if (!_options.AllowUnknownMetrics && _options.AllowedMetricNames.Count > 0 && !_options.AllowedMetricNames.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Metric '{name}' is not permitted");
        }
    }

    private async Task<List<AgentLog>> FilterDuplicateLogsAsync(List<AgentLog> logs, CancellationToken cancellationToken)
    {
        var filtered = new List<AgentLog>();

        foreach (var log in logs)
        {
            var exists = await _context.AgentLogs
                .AsNoTracking()
                .AnyAsync(l => l.KartId == log.KartId && l.TimestampUtc == log.TimestampUtc && l.Level == log.Level && l.Message == log.Message, cancellationToken);

            if (exists)
            {
                _logger.LogDebug("Duplicate agent log ignored ({KartId}, {Timestamp})", log.KartId, log.TimestampUtc);
                continue;
            }

            filtered.Add(log);
        }

        return filtered;
    }

    private async Task UpdateDeviceLastSeenAsync(long kartId, DateTime seenUtc, CancellationToken cancellationToken)
    {
        await UpdateDeviceLastSeenAsync(new Dictionary<long, DateTime> { [kartId] = seenUtc }, cancellationToken);
    }

    private async Task UpdateDeviceLastSeenAsync(IDictionary<long, DateTime> seenUtcMap, CancellationToken cancellationToken)
    {
        if (seenUtcMap.Count == 0)
        {
            return;
        }

        var ids = seenUtcMap.Keys.ToList();
        var devices = await _context.AgentDevices
            .Where(d => ids.Contains(d.AgentDeviceId))
            .ToListAsync(cancellationToken);

        if (devices.Count != ids.Count)
        {
            var missing = ids.Except(devices.Select(d => d.AgentDeviceId)).ToList();
            throw new InvalidOperationException($"Agent devices not registered: {string.Join(", ", missing)}");
        }

        foreach (var device in devices)
        {
            var seenUtc = seenUtcMap[device.AgentDeviceId];
            if (!device.LastSeenUtc.HasValue || device.LastSeenUtc < seenUtc)
            {
                device.LastSeenUtc = seenUtc;
            }

            device.UpdatedUtc = seenUtc;
        }
    }

    private static AgentPolicyModel MapPolicyModel(AgentPolicy policy) => new()
    {
        AgentPolicyId = policy.AgentPolicyId,
        Name = policy.Name,
        Description = policy.Description,
        HeartbeatIntervalSeconds = policy.HeartbeatIntervalSeconds,
        PerformanceIntervalSeconds = policy.PerformanceIntervalSeconds,
        InventoryIntervalMinutes = policy.InventoryIntervalMinutes,
        ConfigurationJson = policy.ConfigurationJson,
        IsActive = policy.IsActive
    };

    private async Task<AlertProcessingResult> ProcessMetricAlertsAsync(long kartId, IReadOnlyCollection<PerfMetricIngest> metrics, CancellationToken cancellationToken)
    {
        if (metrics.Count == 0 || _options.AlertThresholds.Count == 0)
        {
            return AlertProcessingResult.Empty;
        }

        var thresholds = _options.AlertThresholds;
        var relevantMetrics = metrics
            .Where(m => thresholds.ContainsKey(m.MetricName))
            .Select(m => new { m.MetricName, m.MetricValue, m.TsUtc })
            .ToList();

        if (relevantMetrics.Count == 0)
        {
            return AlertProcessingResult.Empty;
        }

        var activeAlerts = await _context.AgentAlerts
            .Where(a => a.AgentDeviceId == kartId && a.ResolvedUtc == null)
            .ToListAsync(cancellationToken);

        var result = new AlertProcessingResult();

        foreach (var metric in relevantMetrics)
        {
            var threshold = thresholds[metric.MetricName];
            var activeAlert = activeAlerts.FirstOrDefault(a => a.MetricName == metric.MetricName);

            if (metric.MetricValue > threshold)
            {
                if (activeAlert is null)
                {
                    var alert = new AgentAlert
                    {
                        AgentDeviceId = kartId,
                        AlertType = "MetricThreshold",
                        Severity = "Warning",
                        MetricName = metric.MetricName,
                        MetricValue = metric.MetricValue,
                        Threshold = threshold,
                        Message = $"{metric.MetricName} exceeded threshold {threshold} with value {metric.MetricValue}.",
                        CreatedUtc = metric.TsUtc
                    };

                    await _context.AgentAlerts.AddAsync(alert, cancellationToken);
                    activeAlerts.Add(alert);
                    result.Raised.Add(alert);
                }
                else
                {
                    activeAlert.MetricValue = metric.MetricValue;
                    activeAlert.Threshold = threshold;
                    activeAlert.Message = $"{metric.MetricName} exceeded threshold {threshold} with value {metric.MetricValue}.";
                }
            }
            else if (activeAlert != null)
            {
                activeAlert.MetricValue = metric.MetricValue;
                activeAlert.ResolvedUtc = metric.TsUtc;
                activeAlert.ResolutionNotes = $"{metric.MetricName} dropped below threshold ({metric.MetricValue} <= {threshold}).";
                result.Resolved.Add(activeAlert);
            }
        }

        return result;
    }

    private async Task NotifyAlertChangesAsync(AlertProcessingResult result, CancellationToken cancellationToken)
    {
        var alerts = result.AllAlerts.ToList();
        if (alerts.Count == 0)
        {
            return;
        }

        var deviceIds = alerts.Select(a => a.AgentDeviceId).Distinct().ToList();
        var deviceMap = await _context.AgentDevices
            .AsNoTracking()
            .Where(d => deviceIds.Contains(d.AgentDeviceId))
            .Select(d => new { d.AgentDeviceId, d.Hostname })
            .ToDictionaryAsync(d => d.AgentDeviceId, d => d.Hostname, cancellationToken);

        foreach (var alert in result.Raised)
        {
            var model = MapAlertNotification(alert, deviceMap);
            await _alertNotifier.NotifyAlertRaisedAsync(model, cancellationToken);
        }

        foreach (var alert in result.Resolved)
        {
            var model = MapAlertNotification(alert, deviceMap);
            await _alertNotifier.NotifyAlertResolvedAsync(model, cancellationToken);
        }
    }

    private static AlertNotificationModel MapAlertNotification(AgentAlert alert, IReadOnlyDictionary<long, string> deviceMap)
    {
        deviceMap.TryGetValue(alert.AgentDeviceId, out var hostname);

        return new AlertNotificationModel
        {
            AlertId = alert.AgentAlertId,
            AgentDeviceId = alert.AgentDeviceId,
            AgentHostname = hostname ?? $"Kart-{alert.AgentDeviceId}",
            AlertType = alert.AlertType,
            Severity = alert.Severity,
            MetricName = alert.MetricName,
            MetricValue = alert.MetricValue,
            Threshold = alert.Threshold,
            Message = alert.Message,
            CreatedUtc = alert.CreatedUtc,
            ResolvedUtc = alert.ResolvedUtc,
            ResolutionNotes = alert.ResolutionNotes
        };
    }

    private sealed class AlertProcessingResult
    {
        public static AlertProcessingResult Empty { get; } = new();

        public List<AgentAlert> Raised { get; } = new();
        public List<AgentAlert> Resolved { get; } = new();
        public IEnumerable<AgentAlert> AllAlerts => Raised.Concat(Resolved);
        public bool HasChanges => Raised.Count > 0 || Resolved.Count > 0;
    }
}

