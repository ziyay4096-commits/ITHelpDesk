using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Data;

public class ServiceDeskDesignTimeDbContextFactory : IDesignTimeDbContextFactory<ServiceDeskDbContext>
{
    public ServiceDeskDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("ServiceDesk");
        if (string.IsNullOrWhiteSpace(connectionString) ||
            connectionString.Contains("<set", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Design-time connection string not configured. Set ConnectionStrings:ServiceDesk.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<ServiceDeskDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(ServiceDeskDesignTimeDbContextFactory).Assembly.FullName);
            sql.EnableRetryOnFailure();
        });

        return new ServiceDeskDbContext(optionsBuilder.Options);
    }
}

