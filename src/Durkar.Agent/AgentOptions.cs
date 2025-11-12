namespace Durkar.Agent;

public class AgentOptions
{
    public string ApiBaseUrl { get; set; } = "http://localhost:5000/";
    public string? ApiKey { get; set; }
    public string? HostnameOverride { get; set; }
    public string? Environment { get; set; }
    public int HeartbeatIntervalSeconds { get; set; } = 300;
    public int PerformanceIntervalSeconds { get; set; } = 60;
    public int RegisterRetrySeconds { get; set; } = 15;
    public int InventoryIntervalMinutes { get; set; } = 60;
    public int LogIntervalMinutes { get; set; } = 5;
    public bool EnableInventorySync { get; set; } = true;
    public bool EnableLogSync { get; set; } = true;
    public bool EnablePolicyRefresh { get; set; } = true;
    public int PolicyRefreshMinutes { get; set; } = 10;
}

