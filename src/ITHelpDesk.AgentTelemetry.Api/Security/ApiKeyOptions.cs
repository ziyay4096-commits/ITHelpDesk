using System.Collections.Generic;

namespace ITHelpDesk.AgentTelemetry.Api.Security;

public class ApiKeyOptions
{
    public const string SectionName = "AgentSecurity";

    /// <summary>
    /// When set to true and at least one key is configured, incoming requests must provide a matching key.
    /// </summary>
    public bool RequireApiKey { get; set; } = true;

    /// <summary>
    /// Header name that agents must use to provide the API key.
    /// </summary>
    public string HeaderName { get; set; } = "X-Api-Key";

    /// <summary>
    /// List of valid API keys. Comparison is case-sensitive by default.
    /// </summary>
    public IList<string> ApiKeys { get; set; } = new List<string>();
}

