using System;
using System.IO;
using Microsoft.Extensions.Configuration;
using ProsumerAuctionPlatform;
using ProsumerAuctionPlatform.DatabaseConnections;
using ProsumerAuctionPlatform.Services;
using Serilog;

var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";

// Configuration precedence: appsettings -> appsettings.{env} -> env vars.
// Local values and secrets arrive as env vars via fnox (fnox.toml; run through `mise run`).
var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile($"appsettings.{environment}.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var settings = SimulationSettings.Load(configuration);
DatabaseConnection.Configure(settings.Database.Path);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.Seq(settings.Seq.Url)
    .CreateLogger();

try
{
    Log.Information("Environment {Environment}, Seq {SeqUrl}, run {CorrelationId}", environment, settings.Seq.Url, Utils.CorrelationId);
    Log.Information("Simulating {Prosumers} prosumer(s) for {Days} day(s) = {Ticks} ticks of {Minutes} min",
        settings.Prosumers.Count, settings.Simulation.Days, settings.TotalTicks, Utils.MinutesPerTick);

    new World(settings).Start();

    Log.Information("Simulation finished");
}
finally
{
    // The run ends on its own; flush so the last events (the summaries) reach Seq.
    Log.CloseAndFlush();
}
