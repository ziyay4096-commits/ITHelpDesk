using System;
using System.Collections.Generic;

namespace Durkar.Agent;

public class AgentMetricsProvider
{
    private readonly Random _random = new();

    public (decimal cpuPercent, decimal ramPercent, IDictionary<string, decimal> extras) GetSample()
    {
        lock (_random)
        {
            var cpu = (decimal)Math.Round(_random.NextDouble() * 50 + 10, 2); // 10 - 60%
            var ram = (decimal)Math.Round(_random.NextDouble() * 60 + 20, 2); // 20 - 80%
            var disk = (decimal)Math.Round(_random.NextDouble() * 70 + 10, 2);

            var extras = new Dictionary<string, decimal>
            {
                ["DiskPercent"] = disk,
                ["TempCelsius"] = (decimal)Math.Round(_random.NextDouble() * 30 + 40, 1)
            };

            return (cpu, ram, extras);
        }
    }
}

