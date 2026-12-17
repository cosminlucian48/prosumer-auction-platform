using System;
using System.IO;
using System.Linq;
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
    .WriteTo.Console(restrictedToMinimumLevel: Serilog.Events.LogEventLevel.Information)   // per-message detail goes to Seq only
    .WriteTo.Seq(settings.Seq.Url)
    .CreateLogger();

try
{
    Log.Information("Environment {Environment}, Seq {SeqUrl}, run {CorrelationId}", environment, settings.Seq.Url, Utils.CorrelationId);
    var households = Community.Build(settings);
    Log.Information("Simulating {Households} household(s) ({Source}), {WithPv} with PV, {WithBattery} with a battery, " +
        "for {Days} day(s) = {Ticks} ticks of {Minutes} min",
        households.Count, settings.Prosumers.Count > 0 ? "manual" : "dataset",
        households.Count(h => h.Capabilities.HasGenerator), households.Count(h => h.Battery != null),
        settings.Simulation.Days, settings.TotalTicks, Utils.MinutesPerTick);

    new World(settings, households).Start();

    Log.Information("Simulation finished");
}
finally
{
    // The run ends on its own; flush so the last events (the summaries) reach Seq.
    Log.CloseAndFlush();
}
