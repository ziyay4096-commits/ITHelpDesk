using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ITHelpDesk.AgentTelemetry.Api.Security;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseAgentApiKey(this IApplicationBuilder builder)
    {
        var options = builder.ApplicationServices.GetRequiredService<IOptions<ApiKeyOptions>>().Value;
        if (!options.RequireApiKey || options.ApiKeys.Count == 0)
        {
            return builder;
        }

        return builder.UseMiddleware<ApiKeyMiddleware>();
    }
}

