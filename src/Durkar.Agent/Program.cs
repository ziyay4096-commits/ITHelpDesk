using Durkar.Agent;
using Durkar.Agent.Inventory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<AgentOptions>(builder.Configuration.GetSection("Agent"));
builder.Services.AddHttpClient("telemetry");
builder.Services.AddSingleton<AgentMetricsProvider>();
builder.Services.AddSingleton<AgentLogGenerator>();
builder.Services.AddSingleton<HostInventoryCollector>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
