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
    var startedAt = DateTimeOffset.Now;
    Log.Information("Environment {Environment}, Seq {SeqUrl}, run {CorrelationId}", environment, settings.Seq.Url, Utils.CorrelationId);
    var households = Community.Build(settings);
    var market = MarketDay.Load(settings.Simulation.PriceDay);
    Log.Information("Simulating {Households} household(s) ({Source}), {WithPv} with PV, {WithBattery} with a battery, {WithCar} with a car, " +
        "for {Days} day(s) = {Ticks} ticks of {Minutes} min",
        households.Count, settings.Prosumers.Count > 0 ? "manual" : "dataset",
        households.Count(h => h.Capabilities.HasGenerator), households.Count(h => h.Battery != null),
        households.Count(h => h.Car != null),
        settings.Simulation.Days, settings.TotalTicks, Utils.MinutesPerTick);

    Log.Information("Market prices: {PriceDay} ({Date})", market.Name, market.Date);

    var recorder = new RunRecorder(households, settings.TotalTicks);
    new World(settings, households, recorder).Start();

    if (!string.IsNullOrWhiteSpace(settings.Run.OutputFolder))
        Log.Information("Run folder: {RunFolder}", RunFolder.Write(settings, recorder, market, startedAt));

    Log.Information("Simulation finished");
}
finally
{
    // The run ends on its own; flush so the last events (the summaries) reach Seq.
    Log.CloseAndFlush();
}
