using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using ProsumerAuctionPlatform.Constants;

namespace ProsumerAuctionPlatform.Services
{
    /// <summary>
    /// All configuration, bound from appsettings.json and environment variables (see README "Configuration").
    /// </summary>
    public sealed class SimulationSettings
    {
        public SimulationOptions Simulation { get; set; } = new();

        /// <summary>Battery defaults; each prosumer may override single values.</summary>
        public BatterySettings Battery { get; set; } = new();

        public List<ProsumerSettings> Prosumers { get; set; } = new();

        public SeqSettings Seq { get; set; } = new();

        public DatabaseSettings Database { get; set; } = new();

        public int TotalTicks => Simulation.Days * Utils.TicksPerDay;

        public static SimulationSettings Load(IConfiguration configuration)
        {
            var settings = configuration.Get<SimulationSettings>() ?? new SimulationSettings();
            settings.Validate();
            return settings;
        }

        private void Validate()
        {
            Require(Simulation.Days >= 1, "Simulation:Days must be at least 1.");
            Require(Simulation.DelayAfterTurnMs >= 0, "Simulation:DelayAfterTurnMs must not be negative.");
            Require(Simulation.FeedInPriceFactor >= 0, "Simulation:FeedInPriceFactor must not be negative.");
            Require(Uri.TryCreate(Seq.Url, UriKind.Absolute, out _), "Seq:Url must be a valid absolute URL.");
            Require(!string.IsNullOrWhiteSpace(Database.Path), "Database:Path is required.");
            Battery.Validate("Battery");

            Require(Prosumers.Count > 0, "at least one prosumer must be defined in Prosumers.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var prosumer in Prosumers)
            {
                prosumer.Name = prosumer.Name.Trim();
                Require(AgentNames.TryGetProsumerId(prosumer.Name, out _),
                    $"prosumer name '{prosumer.Name}' must be 'prosumer<N>' (N = its id in the database).");
                Require(names.Add(prosumer.Name), $"duplicate prosumer name '{prosumer.Name}'.");
                Require(prosumer.Capabilities.HasLoad, $"Prosumers[{prosumer.Name}] must have a load (HasLoad: true).");
                prosumer.BatteryFor(Battery).Validate($"Prosumers[{prosumer.Name}].Battery");
            }
        }

        internal static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException($"Config error: {message}");
        }
    }

    public sealed class SimulationOptions
    {
        /// <summary>Simulated days; each day is 96 ticks of 15 minutes.</summary>
        public int Days { get; set; } = 1;

        /// <summary>Real-time pause after each turn, only to slow a run down for watching.</summary>
        public int DelayAfterTurnMs { get; set; } = 0;

        /// <summary>Exported energy is paid market price × this factor.</summary>
        public double FeedInPriceFactor { get; set; } = 0.5;
    }

    public sealed class BatterySettings
    {
        public double InitialStateOfChargePercent { get; set; } = 0.5;
        public double MaximumCapacity { get; set; } = 15.0;
        public double ChargingEfficiency { get; set; } = 1.0;
        public double DischargingEfficiency { get; set; } = 1.0;

        internal void Validate(string path)
        {
            SimulationSettings.Require(InitialStateOfChargePercent is >= 0 and <= 1, $"{path}.InitialStateOfChargePercent must be in [0, 1].");
            SimulationSettings.Require(MaximumCapacity > 0, $"{path}.MaximumCapacity must be greater than 0.");
            SimulationSettings.Require(ChargingEfficiency is > 0 and <= 1, $"{path}.ChargingEfficiency must be in (0, 1].");
            SimulationSettings.Require(DischargingEfficiency is > 0 and <= 1, $"{path}.DischargingEfficiency must be in (0, 1].");
        }
    }

    public sealed class ProsumerSettings
    {
        /// <summary>"prosumer&lt;N&gt;", where N is the prosumer's id in the database.</summary>
        public string Name { get; set; } = string.Empty;

        public CapabilitySettings Capabilities { get; set; } = new();

        /// <summary>Optional per-prosumer battery values; unset values fall back to the defaults.</summary>
        public BatteryOverrides? Battery { get; set; }

        public BatterySettings BatteryFor(BatterySettings defaults) => new()
        {
            InitialStateOfChargePercent = Battery?.InitialStateOfChargePercent ?? defaults.InitialStateOfChargePercent,
            MaximumCapacity = Battery?.MaximumCapacity ?? defaults.MaximumCapacity,
            ChargingEfficiency = Battery?.ChargingEfficiency ?? defaults.ChargingEfficiency,
            DischargingEfficiency = Battery?.DischargingEfficiency ?? defaults.DischargingEfficiency,
        };
    }

    public sealed class CapabilitySettings
    {
        public bool HasLoad { get; set; } = true;
        public bool HasGenerator { get; set; } = true;
        public bool HasBattery { get; set; } = true;
    }

    public sealed class BatteryOverrides
    {
        public double? InitialStateOfChargePercent { get; set; }
        public double? MaximumCapacity { get; set; }
        public double? ChargingEfficiency { get; set; }
        public double? DischargingEfficiency { get; set; }
    }

    public sealed class SeqSettings
    {
        public string Url { get; set; } = "http://localhost:5341";
    }

    public sealed class DatabaseSettings
    {
        public string Path { get; set; } = "./data/gecad-community.db";
    }
}
