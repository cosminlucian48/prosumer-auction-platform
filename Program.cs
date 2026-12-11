using System;
using System.IO;
using ActressMas;
using ProsumerAuctionPlatform;
using ProsumerAuctionPlatform.Agents.Auctions.DutchAuctioneer;
using ProsumerAuctionPlatform.Agents.EnergyMarket;
using ProsumerAuctionPlatform.Agents.Prosumer;
using ProsumerAuctionPlatform.Agents.Prosumer.Policy;
using ProsumerAuctionPlatform.DatabaseConnections;
using ProsumerAuctionPlatform.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using Serilog;

class Program
{
    private static void Main(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";

        // Configuration precedence: appsettings -> appsettings.{env} -> env vars.
        // Local values and secrets arrive as env vars via fnox (fnox.toml; run through `mise run`).
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true)
            .AddEnvironmentVariables()
            .Build();

        // Initialize configuration service
        var configService = new ConfigurationService(configuration);
        configService.Validate();

        // Ensure database connection uses the typed config source only.
        DatabaseConnection.Configure(configService.DbPath);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .Enrich.FromLogContext()
            .WriteTo.Console()             // still see logs in terminal
            .WriteTo.Seq(configService.SeqUrl)   // send logs to Seq
            .CreateLogger();

        Log.Information("Seq sink URL: {SeqUrl}", configService.SeqUrl);
        Log.Information("Environment profile: {Environment}", environment);

        Log.Information("Starting MAS simulation...");

        // Initialize MAS environment
        var world = new World(
            0,
            configService.Delay,
            batteryInitialStateOfChargePercent: configService.BatteryInitialStateOfChargePercent,
            batteryMaximumCapacity: configService.BatteryMaximumCapacity,
            batteryChargingEfficiency: configService.BatteryChargingEfficiency,
            batteryDischargingEfficiency: configService.BatteryDischargingEfficiency);

        var prosumerDefinitions = configService.GetProsumerDefinitions();

        // Build the policy service once — shared across all prosumer agents (all run the same mode).
        IPolicyDecisionService policyService = BuildPolicyService(configService);

        var dutchAuctioneerAgent = new DutchAuctioneerAgent(configService.EnergyMarketParticipantsSignUpInterval);

        foreach (var prosumer in prosumerDefinitions)
        {
            var prosumerAgent = new ProsumerAgent(prosumer.Capabilities, policyService);
            world.AddProsumer(
                prosumerAgent,
                prosumer.Name,
                prosumer.Capabilities,
                prosumer.Battery);
        }
        
        // world.Add(dutchAuctioneerAgent);

        Log.Information($"Starting MAS world {Utils.CorrelationId}...");
        world.Start();

        Log.Information("MAS simulation finished.");
    }

    private static IPolicyDecisionService BuildPolicyService(IConfigurationService config)
    {
        var deterministic = new DeterministicPolicyDecisionService();

        if (config.PolicyMode != PolicyMode.AI)
        {
            Log.Information("Policy mode: Deterministic");
            return deterministic;
        }

        var opts = config.AiPolicyOptions;

        if (string.IsNullOrWhiteSpace(opts.ApiKey))
        {
            Log.Warning(
                "PolicyMode is AI but AiPolicy:ApiKey is not set — falling back to Deterministic. " +
                "Supply the key via user secrets (AiPolicy:ApiKey) or the env var AiPolicy__ApiKey.");
            return deterministic;
        }

        var openAiClient = new OpenAIClient(
            new System.ClientModel.ApiKeyCredential(opts.ApiKey),
            new OpenAIClientOptions { Endpoint = new Uri(opts.Endpoint) });

        IChatClient chatClient = openAiClient
            .GetChatClient(opts.Model)
            .AsIChatClient();

        Log.Information("Policy mode: AI — endpoint {Endpoint}, model {Model}", opts.Endpoint, opts.Model);

        return new AiPolicyDecisionService(chatClient, opts, deterministic);
    }
}