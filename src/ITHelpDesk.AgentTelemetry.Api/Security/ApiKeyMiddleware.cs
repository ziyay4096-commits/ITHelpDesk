using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ITHelpDesk.AgentTelemetry.Api.Security;

public class ApiKeyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiKeyMiddleware> _logger;
    private readonly ApiKeyOptions _options;
    private readonly string _requiredPathPrefix = "/api/telemetry";

    public ApiKeyMiddleware(RequestDelegate next, IOptions<ApiKeyOptions> options, ILogger<ApiKeyMiddleware> logger)
    {
        _next = next;
        _logger = logger;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_options.RequireApiKey || _options.ApiKeys.Count == 0)
        {
            await _next(context);
            return;
        }

        if (!context.Request.Path.StartsWithSegments(_requiredPathPrefix))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(_options.HeaderName, out var providedKeys))
        {
            _logger.LogWarning("Request to {Path} blocked: missing API key.", context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("API key is required.");
            return;
        }

        var key = providedKeys.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key))
        {
            _logger.LogWarning("Request to {Path} blocked: missing API key.", context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("API key is required.");
            return;
        }

        if (!_options.ApiKeys.Contains(key))
        {
            _logger.LogWarning("Request to {Path} blocked: invalid API key.", context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("API key is not valid.");
            return;
        }

        await _next(context);
    }
}

