using System;
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>
        /// Manual households for hand-made test cases. When empty (the default), the households come
        /// from the dataset (see <see cref="Community"/>).
        /// </summary>
        public List<ProsumerSettings> Prosumers { get; set; } = new();

        public RunSettings Run { get; set; } = new();

        public SeqSettings Seq { get; set; } = new();

        public DatabaseSettings Database { get; set; } = new();

        public int TotalTicks => Simulation.Days * Utils.TicksPerDay;

        /// <summary>The run's name in the run folder and in MLflow: <c>Run:Name</c>, or else the mechanism.</summary>
        public string RunName => string.IsNullOrEmpty(Run.Name) ? Simulation.Mechanism : Run.Name;

        public static SimulationSettings Load(IConfiguration configuration)
        {
            var settings = configuration.Get<SimulationSettings>() ?? new SimulationSettings();
            settings.Validate();
            return settings;
        }

        /// <summary>
        /// What is being simulated, including the price day: costs are only comparable between runs with
        /// the same prices and the same demand, so each price day, with or without cars, is its own scenario (and its own experiment in MLflow).
        /// </summary>
        public string Scenario =>
            $"{Run.Scenario}{(Simulation.ElectricCars ? "-cars" : "")}-{Simulation.PriceDay}";

        private void Validate()
        {
            Require(Simulation.Days >= 1, "Simulation:Days must be at least 1.");
            Require(Simulation.DelayAfterTurnMs >= 0, "Simulation:DelayAfterTurnMs must not be negative.");
            Require(Uri.TryCreate(Seq.Url, UriKind.Absolute, out _), "Seq:Url must be a valid absolute URL.");
            Require(!string.IsNullOrWhiteSpace(Database.Path), "Database:Path is required.");
            Battery.Validate("Battery");
            Require(Simulation.Mechanism == SimulationOptions.Baseline,
                $"Simulation:Mechanism must be '{SimulationOptions.Baseline}'; no other mechanism exists yet.");
            Require(!string.IsNullOrWhiteSpace(Simulation.PriceDay), "Simulation:PriceDay is required.");
            Require(Simulation.CableLimitKw > 0, "Simulation:CableLimitKw must be greater than 0.");
            Require(Simulation.OverloadEurPerKWh >= 0, "Simulation:OverloadEurPerKWh must not be negative.");
            Require(IsSlug(Run.Scenario), "Run:Scenario may only contain letters, digits, '-' and '_'.");
            Require(IsSlug(RunName), "Run:Name may only contain letters, digits, '-' and '_'.");

            Require(Prosumers.Count == 0 || Simulation.HouseholdIds.Count == 0,
                "use either Prosumers (manual households) or Simulation:HouseholdIds (dataset households), not both.");
            Require(Simulation.HouseholdIds.Distinct().Count() == Simulation.HouseholdIds.Count,
                "Simulation:HouseholdIds contains duplicates.");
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

        private static bool IsSlug(string text) =>
            text.Length > 0 && text.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

        internal static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException($"Config error: {message}");
        }
    }

    public sealed class SimulationOptions
    {
        public const string Baseline = "baseline";

        /// <summary>How households are coordinated. Only the baseline (each household alone) exists so far.</summary>
        public string Mechanism { get; set; } = Baseline;

        /// <summary>
        /// Which day's market prices to use: small-spread, median-spread or large-spread. Prices don't
        /// influence the baseline's behaviour, only what its energy costs on the market.
        /// </summary>
        public string PriceDay { get; set; } = "median-spread";

        /// <summary>Whether dataset households have their electric car (one each). Manual households never do.</summary>
        public bool ElectricCars { get; set; } = true;

        /// <summary>The most power the community's shared cable may carry, in either direction (kW).</summary>
        public double CableLimitKw { get; set; } = 400;

        /// <summary>
        /// Extra charge per kWh above the cable limit. It isn't a real tariff: it is the rule of the game
        /// that makes the cable matter to self-interested households (ADR-009).
        /// </summary>
        public double OverloadEurPerKWh { get; set; } = 0.5;

        /// <summary>Simulated days; each day is 96 ticks of 15 minutes.</summary>
        public int Days { get; set; } = 1;

        /// <summary>Real-time pause after each turn, only to slow a run down for watching.</summary>
        public int DelayAfterTurnMs { get; set; } = 0;

        /// <summary>Dataset households to simulate (ids 1–250). Empty = all.</summary>
        public List<int> HouseholdIds { get; set; } = new();
    }

    /// <summary>How a run is labelled and where its results go (docs/features/results.md).</summary>
    public sealed class RunSettings
    {
        /// <summary>First part of the scenario's name; the price day is added to it.</summary>
        public string Scenario { get; set; } = "normal-day";

        /// <summary>Optional name; empty = the mechanism.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Where run folders are created; empty = don't write one.</summary>
        public string OutputFolder { get; set; } = "./runs";
    }

    public sealed class BatterySettings
    {
        public double InitialStateOfChargePercent { get; set; } = 0.5;
        public double MaximumCapacity { get; set; } = 15.0;
        public double ChargingEfficiency { get; set; } = 1.0;
        public double DischargingEfficiency { get; set; } = 1.0;

        /// <summary>Maximum charging power in kW; null = unlimited.</summary>
        public double? MaxChargeKw { get; set; }

        /// <summary>Maximum discharging power in kW; null = unlimited.</summary>
        public double? MaxDischargeKw { get; set; }

        /// <summary>Energy stored at the start of a run (kWh).</summary>
        internal double InitialChargeKWh => MaximumCapacity * InitialStateOfChargePercent;

        internal void Validate(string path)
        {
            SimulationSettings.Require(MaxChargeKw is null or > 0, $"{path}.MaxChargeKw must be greater than 0.");
            SimulationSettings.Require(MaxDischargeKw is null or > 0, $"{path}.MaxDischargeKw must be greater than 0.");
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
            MaxChargeKw = Battery?.MaxChargeKw ?? defaults.MaxChargeKw,
            MaxDischargeKw = Battery?.MaxDischargeKw ?? defaults.MaxDischargeKw,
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
        public double? MaxChargeKw { get; set; }
        public double? MaxDischargeKw { get; set; }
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
