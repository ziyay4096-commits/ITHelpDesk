using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Durkar.Agent.Inventory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Durkar.Agent;

public class Worker : BackgroundService
{
    private const string ApiKeyHeader = "X-Api-Key";
    private static readonly JsonSerializerOptions InventoryJsonOptions = new(JsonSerializerDefaults.General)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptionsMonitor<AgentOptions> _options;
    private readonly AgentMetricsProvider _metricsProvider;
    private readonly HostInventoryCollector _inventoryCollector;
    private readonly AgentLogGenerator _logGenerator;
    private readonly ILogger<Worker> _logger;

    private long _kartId;
    private AgentPolicyResponse? _policy;

    public Worker(
        IHttpClientFactory httpClientFactory,
        IOptionsMonitor<AgentOptions> options,
        AgentMetricsProvider metricsProvider,
        HostInventoryCollector inventoryCollector,
        AgentLogGenerator logGenerator,
        ILogger<Worker> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options;
        _metricsProvider = metricsProvider;
        _inventoryCollector = inventoryCollector;
        _logGenerator = logGenerator;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Durkar Agent starting. Host: {Host}", Environment.MachineName);

        while (!stoppingToken.IsCancellationRequested)
        {
            if (await TryRegisterAsync(stoppingToken))
            {
                break;
            }

            var retry = Math.Max(5, _options.CurrentValue.RegisterRetrySeconds);
            _logger.LogInformation("Retrying registration in {Delay}s", retry);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(retry), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        if (_kartId == 0 || stoppingToken.IsCancellationRequested)
        {
            _logger.LogWarning("Agent registration was not completed. Stopping.");
            return;
        }

        var heartbeatInterval = GetHeartbeatInterval();
        var performanceInterval = GetPerformanceInterval();
        var inventoryInterval = GetInventoryInterval();
        var logInterval = GetLogInterval();

        _logger.LogInformation(
            "Agent {KartId} registered. Heartbeat every {Heartbeat}, performance every {Performance}, inventory every {Inventory}, logs every {Logs}.",
            _kartId,
            heartbeatInterval,
            performanceInterval,
            inventoryInterval?.ToString() ?? "disabled",
            logInterval?.ToString() ?? "disabled");

        var loops = new List<Task>
        {
            RunHeartbeatLoopAsync(GetHeartbeatInterval, stoppingToken),
            RunPerformanceLoopAsync(GetPerformanceInterval, stoppingToken),
            RunInventoryLoopAsync(GetInventoryInterval, stoppingToken),
            RunLogLoopAsync(GetLogInterval, stoppingToken),
            RunPolicyRefreshLoopAsync(GetPolicyRefreshInterval, stoppingToken)
        };

        await Task.WhenAll(loops);
    }

    private async Task<bool> TryRegisterAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var client = CreateClient();
            var registration = BuildRegistrationRequest();
            var response = await client.PostAsJsonAsync("api/telemetry/register", registration, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Agent registration failed with status {StatusCode}", response.StatusCode);
                return false;
            }

            var registrationResponse = await response.Content.ReadFromJsonAsync<AgentRegistrationResponse>(cancellationToken: cancellationToken);
            if (registrationResponse is null)
            {
                _logger.LogWarning("Agent registration returned empty response.");
                return false;
            }

            _kartId = registrationResponse.KartId;
            _policy = registrationResponse.Policy;
            return true;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Agent registration error.");
            return false;
        }
    }

    private async Task RunHeartbeatLoopAsync(Func<TimeSpan> intervalProvider, CancellationToken cancellationToken)
    {
        await SendHeartbeatAsync(cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var interval = intervalProvider();
                await Task.Delay(interval, cancellationToken);
                await SendHeartbeatAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Heartbeat failed.");
            }
        }
    }

    private async Task RunPerformanceLoopAsync(Func<TimeSpan> intervalProvider, CancellationToken cancellationToken)
    {
        await SendPerformanceAsync(cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var interval = intervalProvider();
                await Task.Delay(interval, cancellationToken);
                await SendPerformanceAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Performance submission failed.");
            }
        }
    }

    private async Task RunInventoryLoopAsync(Func<TimeSpan?> intervalProvider, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var interval = intervalProvider();
                if (interval is null)
                {
                    await Task.Delay(TimeSpan.FromMinutes(1), cancellationToken);
                    continue;
                }

                await SendInventoryAsync(cancellationToken);
                await Task.Delay(interval.Value, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Inventory submission failed.");
            }
        }
    }

    private async Task RunLogLoopAsync(Func<TimeSpan?> intervalProvider, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var interval = intervalProvider();
                if (interval is null)
                {
                    await Task.Delay(TimeSpan.FromMinutes(1), cancellationToken);
                    continue;
                }

                await SendLogBatchAsync(cancellationToken);
                await Task.Delay(interval.Value, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Log submission failed.");
            }
        }
    }

    private async Task RunPolicyRefreshLoopAsync(Func<TimeSpan?> intervalProvider, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TimeSpan? interval = null;
            try
            {
                interval = intervalProvider();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Policy interval evaluation failed.");
            }

            try
            {
                await Task.Delay(interval ?? TimeSpan.FromMinutes(1), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (interval is null)
            {
                continue;
            }

            try
            {
                await RefreshPolicyAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Policy refresh failed.");
            }
        }
    }

    private async Task SendInventoryAsync(CancellationToken cancellationToken)
    {
        if (_kartId == 0)
        {
            return;
        }

        var snapshot = _inventoryCollector.Collect();
        if (snapshot.OperatingSystem is null &&
            snapshot.Processors.Count == 0 &&
            snapshot.MemoryModules.Count == 0 &&
            snapshot.Disks.Count == 0)
        {
            _logger.LogDebug("Inventory snapshot empty; skipping.");
            return;
        }

        var payload = BuildInventoryPayload(snapshot);
        var serialized = JsonSerializer.Serialize(payload, InventoryJsonOptions);
        var request = new InventoryRequest { Payload = serialized };

        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("api/telemetry/inventory", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Inventory submission failed with status {StatusCode}. Body: {Body}", response.StatusCode, body);
        }
        else
        {
            _logger.LogDebug("Inventory submitted ({Length} bytes).", serialized.Length);
        }
    }

    private async Task SendLogBatchAsync(CancellationToken cancellationToken)
    {
        if (_kartId == 0)
        {
            return;
        }

        var options = _options.CurrentValue;
        if (!options.EnableLogSync)
        {
            return;
        }

        var batch = _logGenerator.GenerateBatch(_kartId, Environment.MachineName);
        if (batch.Count == 0)
        {
            return;
        }

        var request = new AgentLogBatchRequest
        {
            Logs = batch.Select(log => new AgentLogRequest
            {
                KartId = _kartId,
                Level = log.Level,
                Message = log.Message,
                TimestampUtc = log.TimestampUtc,
                Machine = log.Machine,
                Source = log.Source,
                Process = log.Process,
                ThreadId = log.ThreadId,
                Exception = log.Exception,
                Properties = log.Properties
            }).ToList()
        };

        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("api/telemetry/logs", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Log submission failed with status {StatusCode}. Body: {Body}", response.StatusCode, body);
        }
    }

    private async Task RefreshPolicyAsync(CancellationToken cancellationToken)
    {
        if (_kartId == 0)
        {
            return;
        }

        using var client = CreateClient();
        var response = await client.GetAsync($"api/telemetry/policy/{_kartId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            _logger.LogDebug("No policy assigned to agent {KartId}.", _kartId);
            return;
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Policy fetch failed with status {StatusCode}. Body: {Body}", response.StatusCode, body);
            return;
        }

        var policy = await response.Content.ReadFromJsonAsync<AgentPolicyResponse>(cancellationToken: cancellationToken);
        if (policy is null)
        {
            _logger.LogWarning("Policy fetch returned empty payload.");
            return;
        }

        var previous = _policy;
        _policy = policy;

        if (previous is null ||
            previous.AgentPolicyId != policy.AgentPolicyId ||
            previous.HeartbeatIntervalSeconds != policy.HeartbeatIntervalSeconds ||
            previous.PerformanceIntervalSeconds != policy.PerformanceIntervalSeconds ||
            previous.InventoryIntervalMinutes != policy.InventoryIntervalMinutes)
        {
            _logger.LogInformation("Policy updated. Id={PolicyId}, Heartbeat={Heartbeat}s, Performance={Performance}s, Inventory={Inventory}m.",
                policy.AgentPolicyId,
                policy.HeartbeatIntervalSeconds,
                policy.PerformanceIntervalSeconds,
                policy.InventoryIntervalMinutes);
        }
    }

    private object BuildInventoryPayload(HostInventorySnapshot snapshot)
    {
        var cpu = snapshot.Processors.FirstOrDefault();
        var os = snapshot.OperatingSystem;
        var macAddresses = GetMacAddresses();
        var options = _options.CurrentValue;

        var ramModules = snapshot.MemoryModules
            .Select((module, index) => new
            {
                slot = string.IsNullOrWhiteSpace(module.Slot) ? $"DIMM{index + 1}" : module.Slot,
                serialNumber = module.SerialNumber,
                brand = module.Manufacturer,
                speedMHz = module.SpeedMHz,
                capacityGB = ToGigabytes(module.CapacityBytes),
                ddrGen = (string?)null
            })
            .ToArray();

        var disks = snapshot.Disks
            .Select(disk => new
            {
                serialKey = disk.DeviceId,
                serialNumber = disk.DeviceId,
                brand = (string?)null,
                model = disk.VolumeName,
                type = "LocalDisk",
                @interface = "Unknown",
                totalGB = ToGigabytes(disk.SizeBytes),
                freeGB = ToGigabytes(disk.FreeBytes),
                smartHealth = (bool?)null,
                speedMBps = (decimal?)null
            })
            .ToArray();

        return new
        {
            kartId = _kartId,
            capturedUtc = snapshot.CapturedUtc,
            environment = options.Environment,
            hardware = new
            {
                cpu = cpu is null
                    ? null
                    : new
                    {
                        brand = cpu.Manufacturer ?? cpu.Name,
                        model = cpu.Name,
                        cores = cpu.Cores,
                        threads = cpu.LogicalProcessors,
                        maxClockMHz = cpu.MaxClockMHz
                    },
                os = os is null
                    ? null
                    : new
                    {
                        name = os.Name,
                        version = os.Version,
                        build = os.Build,
                        architecture = os.Architecture
                    },
                ramModules,
                disks
            },
            runtime = new
            {
                agentVersion = GetAgentVersion(),
                processId = Environment.ProcessId
            },
            identifiers = new
            {
                hostname = GetHostName(),
                machineName = Environment.MachineName,
                macAddresses
            }
        };
    }

    private TimeSpan GetHeartbeatInterval()
    {
        var seconds = _policy?.HeartbeatIntervalSeconds ?? _options.CurrentValue.HeartbeatIntervalSeconds;
        if (seconds <= 0)
        {
            seconds = 15;
        }

        return TimeSpan.FromSeconds(Math.Max(5, seconds));
    }

    private TimeSpan GetPerformanceInterval()
    {
        var seconds = _policy?.PerformanceIntervalSeconds ?? _options.CurrentValue.PerformanceIntervalSeconds;
        if (seconds <= 0)
        {
            seconds = 30;
        }

        return TimeSpan.FromSeconds(Math.Max(5, seconds));
    }

    private TimeSpan? GetInventoryInterval()
    {
        if (!_options.CurrentValue.EnableInventorySync)
        {
            return null;
        }

        var minutes = _policy?.InventoryIntervalMinutes ?? _options.CurrentValue.InventoryIntervalMinutes;
        if (minutes <= 0)
        {
            return null;
        }

        return TimeSpan.FromMinutes(Math.Max(1, minutes));
    }

    private TimeSpan? GetLogInterval()
    {
        if (!_options.CurrentValue.EnableLogSync)
        {
            return null;
        }

        var minutes = _options.CurrentValue.LogIntervalMinutes;
        if (minutes <= 0)
        {
            return null;
        }

        return TimeSpan.FromMinutes(Math.Max(1, minutes));
    }

    private TimeSpan? GetPolicyRefreshInterval()
    {
        if (!_options.CurrentValue.EnablePolicyRefresh)
        {
            return null;
        }

        var minutes = _options.CurrentValue.PolicyRefreshMinutes;
        if (minutes <= 0)
        {
            return null;
        }

        return TimeSpan.FromMinutes(Math.Max(1, minutes));
    }

    private static decimal? ToGigabytes(long? bytes)
    {
        if (!bytes.HasValue)
        {
            return null;
        }

        const decimal divisor = 1024m * 1024m * 1024m;
        return Math.Round(bytes.Value / divisor, 2, MidpointRounding.AwayFromZero);
    }

    private static IReadOnlyCollection<string> GetMacAddresses()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(nic => nic.OperationalStatus == OperationalStatus.Up && nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .Select(nic => nic.GetPhysicalAddress()?.ToString())
                .Where(address => !string.IsNullOrWhiteSpace(address))
                .Select(address => address!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    private async Task SendHeartbeatAsync(CancellationToken cancellationToken)
    {
        using var client = CreateClient();
        var request = new HeartbeatRequest
        {
            KartId = _kartId,
            TimestampUtc = DateTime.UtcNow
        };

        var response = await client.PostAsJsonAsync("api/telemetry/heartbeat", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Heartbeat failed with status {StatusCode}", response.StatusCode);
        }
    }

    private async Task SendPerformanceAsync(CancellationToken cancellationToken)
    {
        var (cpu, ram, extras) = _metricsProvider.GetSample();
        var payload = new PerfSampleRequest
        {
            KartId = _kartId,
            TimestampUtc = DateTime.UtcNow,
            CpuPercent = cpu,
            RamPercent = ram,
            Metrics = extras
        };

        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("api/telemetry/performance", payload, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Performance sample failed with status {StatusCode}", response.StatusCode);
        }
    }

    private AgentRegistrationRequest BuildRegistrationRequest()
    {
        var options = _options.CurrentValue;
        var hostname = !string.IsNullOrWhiteSpace(options.HostnameOverride)
            ? options.HostnameOverride
            : GetHostName();

        return new AgentRegistrationRequest
        {
            Hostname = hostname,
            AgentVersion = GetAgentVersion(),
            Environment = options.Environment,
            ExternalId = options.HostnameOverride,
            MachineName = Environment.MachineName,
            OperatingSystem = RuntimeInformation.OSDescription,
            OsVersion = Environment.OSVersion.VersionString,
            OperatingUser = Environment.UserName,
            IpAddress = GetLocalIp(),
            MacAddress = GetMacAddress()
        };
    }

    private HttpClient CreateClient()
    {
        var client = _httpClientFactory.CreateClient("telemetry");
        var options = _options.CurrentValue;

        if (!string.IsNullOrWhiteSpace(options.ApiBaseUrl) &&
            client.BaseAddress?.ToString() != options.ApiBaseUrl)
        {
            client.BaseAddress = new Uri(options.ApiBaseUrl, UriKind.RelativeOrAbsolute);
            if (!client.BaseAddress.IsAbsoluteUri)
            {
                throw new InvalidOperationException("Agent:ApiBaseUrl must be an absolute URI.");
            }
        }

        client.DefaultRequestHeaders.Remove(ApiKeyHeader);
        if (!string.IsNullOrWhiteSpace(options.ApiKey))
        {
            client.DefaultRequestHeaders.Add(ApiKeyHeader, options.ApiKey);
        }

        return client;
    }

    private static string GetHostName()
    {
        try
        {
            return System.Net.Dns.GetHostName();
        }
        catch
        {
            return Environment.MachineName;
        }
    }

    private static string? GetLocalIp()
    {
        try
        {
            var hostEntry = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
            return hostEntry.AddressList
                .FirstOrDefault(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?
                .ToString();
        }
        catch
        {
            return null;
        }
    }

    private static string? GetMacAddress()
    {
        var addresses = GetMacAddresses();
        return addresses.FirstOrDefault();
    }

    private static string GetAgentVersion() => typeof(Worker).Assembly.GetName().Version?.ToString() ?? "1.0.0";

    private sealed record AgentRegistrationRequest
    {
        public string Hostname { get; init; } = null!;
        public string AgentVersion { get; init; } = null!;
        public string? ExternalId { get; init; }
        public string? MachineName { get; init; }
        public string? OperatingSystem { get; init; }
        public string? OsVersion { get; init; }
        public string? Environment { get; init; }
        public string? OperatingUser { get; init; }
        public string? IpAddress { get; init; }
        public string? MacAddress { get; init; }
        public string? PolicyVersion { get; init; }
    }

    private sealed record AgentRegistrationResponse
    {
        public long KartId { get; init; }
        public AgentPolicyResponse? Policy { get; init; }
    }

    private sealed record AgentPolicyResponse
    {
        public long AgentPolicyId { get; init; }
        public int HeartbeatIntervalSeconds { get; init; }
        public int PerformanceIntervalSeconds { get; init; }
        public int InventoryIntervalMinutes { get; init; }
        public string? ConfigurationJson { get; init; }
        public string? Name { get; init; }
        public string? Description { get; init; }
    }

    private sealed record HeartbeatRequest
    {
        public long KartId { get; init; }
        public DateTime TimestampUtc { get; init; }
    }

    private sealed record PerfSampleRequest
    {
        public long KartId { get; init; }
        public DateTime TimestampUtc { get; init; }
        public decimal CpuPercent { get; init; }
        public decimal RamPercent { get; init; }
        public IDictionary<string, decimal> Metrics { get; init; } = new Dictionary<string, decimal>();
    }

    private sealed record InventoryRequest
    {
        public string Payload { get; init; } = string.Empty;
    }

    private sealed record AgentLogBatchRequest
    {
        public IReadOnlyCollection<AgentLogRequest> Logs { get; init; } = Array.Empty<AgentLogRequest>();
    }

    private sealed record AgentLogRequest
    {
        public long KartId { get; init; }
        public string Level { get; init; } = "Information";
        public string? Message { get; init; }
        public DateTime TimestampUtc { get; init; }
        public string? Machine { get; init; }
        public string? Source { get; init; }
        public string? Process { get; init; }
        public int? ThreadId { get; init; }
        public string? Exception { get; init; }
        public string? Properties { get; init; }
    }
}
