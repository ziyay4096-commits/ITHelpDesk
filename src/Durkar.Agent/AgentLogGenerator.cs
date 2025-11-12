using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Durkar.Agent;

public class AgentLogGenerator
{
    private static readonly string[] Levels = { "Information", "Information", "Information", "Warning", "Error" };
    private static readonly string[] Components = { "Telemetry", "Inventory", "Command", "Policy", "Diagnostics" };
    private static readonly string[] Actions = { "completed", "scheduled", "skipped", "failed", "queued" };
    private readonly Random _random = new();

    public IReadOnlyCollection<AgentLogEntry> GenerateBatch(long kartId, string machineName)
    {
        var count = _random.Next(1, 4);
        var now = DateTime.UtcNow;
        var logs = new List<AgentLogEntry>(count);

        for (var i = 0; i < count; i++)
        {
            var level = Levels[_random.Next(Levels.Length)];
            var component = Components[_random.Next(Components.Length)];
            var action = Actions[_random.Next(Actions.Length)];
            var message = $"[{component}] Operation {action}.";

            string? exception = null;
            if (string.Equals(level, "Error", StringComparison.OrdinalIgnoreCase))
            {
                exception = "System.InvalidOperationException: Simulated failure for diagnostics\r\n   at Durkar.Agent.Worker.ExecuteAsync(...)";
            }

            var properties = JsonSerializer.Serialize(new
            {
                kartId,
                machineName,
                component,
                latencyMs = _random.Next(10, 500),
                correlationId = Guid.NewGuid().ToString("N")
            });

            logs.Add(new AgentLogEntry
            {
                Level = level,
                Message = message,
                TimestampUtc = now.AddSeconds(-_random.Next(0, 15)),
                Machine = machineName,
                Source = $"Durkar.Agent.{component}",
                Process = "Durkar.Agent",
                ThreadId = _random.Next(1, Environment.ProcessorCount * 4),
                Exception = exception,
                Properties = properties
            });
        }

        return logs;
    }
}

public class AgentLogEntry
{
    public string Level { get; init; } = "Information";
    public string Message { get; init; } = string.Empty;
    public DateTime TimestampUtc { get; init; }
    public string Machine { get; init; } = string.Empty;
    public string Source { get; init; } = "Durkar.Agent";
    public string Process { get; init; } = "Durkar.Agent";
    public int ThreadId { get; init; }
    public string? Exception { get; init; }
    public string? Properties { get; init; }
}

