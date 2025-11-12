using ITHelpDesk.ServiceDesk.Core.Services;
using ITHelpDesk.ServiceDesk.Infrastructure.Data;
using ITHelpDesk.ServiceDesk.Infrastructure.Options;
using ITHelpDesk.ServiceDesk.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ServiceDesk");
        if (string.IsNullOrWhiteSpace(connectionString) ||
            connectionString.Contains("<set", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Connection string 'ServiceDesk' must be provided via configuration or user secrets.");
        }

        services.AddDbContext<ServiceDeskDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(ServiceDeskDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure();
            });
        });

        var telemetrySection = configuration.GetSection("Telemetry");
        services.Configure<TelemetryOptions>(options => telemetrySection.Bind(options));

        services.AddHttpClient();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<ISlaService, SlaService>();
        services.AddScoped<ICmdbService, CmdbService>();
        services.AddScoped<IKnowledgeBaseService, KnowledgeBaseService>();
        services.AddScoped<IAgentTelemetryService, AgentTelemetryService>();
        services.AddScoped<IAgentCommandService, AgentCommandService>();
        services.AddScoped<IReportingService, ReportingService>();
        services.AddScoped<IAlertNotificationService, AlertNotificationService>();

        return services;
    }
}

