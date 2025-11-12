using FluentValidation;
using FluentValidation.AspNetCore;
using ITHelpDesk.AgentTelemetry.Api.Security;
using ITHelpDesk.ServiceDesk.Infrastructure.Extensions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

const string DefaultCorsPolicy = "DefaultCorsPolicy";

builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console();
});

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

builder.Services.Configure<ApiKeyOptions>(builder.Configuration.GetSection(ApiKeyOptions.SectionName));

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy(DefaultCorsPolicy, policy =>
    {
        if (allowedOrigins.Length == 0)
        {
            policy.DisallowCredentials()
                .SetIsOriginAllowed(_ => false);
        }
        else
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseAgentApiKey();
app.UseCors(DefaultCorsPolicy);
app.MapControllers();

app.Run();
