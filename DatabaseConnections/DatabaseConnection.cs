using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Serilog;
using SQLite;

namespace ProsumerAuctionPlatform.DatabaseConnections
{
    /// <summary>
    /// Read-only access to the simulation data (data/gecad-community.db, built by
    /// data/build_database.py from the GECAD energy community dataset and OMIE market prices).
    /// Energy is in kWh per 15-minute period; periods run 0..95 within a day.
    /// One shared connection; the simulation runs sequentially, so no locking is needed.
    /// </summary>
    public sealed class DatabaseConnection
    {
        private static string _databasePath = "./data/gecad-community.db";
        private static readonly Lazy<DatabaseConnection> LazyInstance = new(() => new DatabaseConnection(_databasePath));

        private readonly SQLiteConnection _connection;

        /// <summary>Sets the database file. Call once at startup, before <see cref="Instance"/> is used.</summary>
        public static void Configure(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Database path cannot be empty.", nameof(databasePath));
            _databasePath = databasePath;
        }

        public static DatabaseConnection Instance => LazyInstance.Value;

        private DatabaseConnection(string databasePath)
        {
            string fullPath = Path.GetFullPath(databasePath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException(
                    $"Simulation database not found at '{fullPath}'. Set Database:Path, or build it with `mise run data`.", fullPath);

            _connection = new SQLiteConnection(fullPath, SQLiteOpenFlags.ReadOnly);
            Log.Information("SQLite database: {DatabasePath}", fullPath);
        }

        /// <summary>Consumption of a household in a period (kWh), or null if there is no row.</summary>
        public double? GetLoadKWh(int prosumerId, int period) =>
            _connection.Query<EnergyRow>(
                "SELECT EnergyKWh FROM Load WHERE ProsumerId = ? AND Period = ?", prosumerId, period)
                .FirstOrDefault()?.EnergyKWh;

        /// <summary>PV generation of a household in a period (kWh), or null if there is no row.</summary>
        public double? GetGenerationKWh(int prosumerId, int period) =>
            _connection.Query<EnergyRow>(
                "SELECT EnergyKWh FROM Generation WHERE ProsumerId = ? AND Period = ?", prosumerId, period)
                .FirstOrDefault()?.EnergyKWh;

        /// <summary>The household's retail tariff in a period (€/kWh), or null if there is no row.</summary>
        public TariffRow? GetTariff(int prosumerId, int period) =>
            _connection.Query<TariffRow>(
                "SELECT BuyEurPerKWh, SellEurPerKWh FROM Tariff WHERE ProsumerId = ? AND Period = ?", prosumerId, period)
                .FirstOrDefault();

        /// <summary>All households with their PV flag, battery (model data joined in) and electric car.</summary>
        public List<HouseholdRow> GetHouseholds() =>
            _connection.Query<HouseholdRow>(
                @"SELECT h.ProsumerId, h.HasPv, h.BatteryModel, h.InitialChargeKWh,
                         IFNULL(b.CapacityKWh, 0) AS CapacityKWh, IFNULL(b.MaxChargeKw, 0) AS MaxChargeKw,
                         IFNULL(b.MaxDischargeKw, 0) AS MaxDischargeKw, IFNULL(b.RoundTripEfficiency, 1) AS RoundTripEfficiency,
                         c.DailyEnergyKWh AS CarDailyEnergyKWh, c.DeparturePeriod, c.ArrivalPeriod, c.ChargerKw
                  FROM Household h LEFT JOIN BatteryModel b ON b.Model = h.BatteryModel
                                   LEFT JOIN ElectricCar c ON c.ProsumerId = h.ProsumerId
                  ORDER BY h.ProsumerId");

        /// <summary>The 96 market prices of a named price day, in order; empty if the name is unknown.</summary>
        public List<MarketPriceRow> GetMarketPrices(string priceDay) =>
            _connection.Query<MarketPriceRow>(
                @"SELECT p.Date, p.EurPerKWh FROM MarketPrice p JOIN PriceDay d ON d.Date = p.Date
                  WHERE d.Name = ? ORDER BY p.Period", priceDay);

        /// <summary>The names of the price days, from the smallest to the largest price spread.</summary>
        public List<string> GetPriceDayNames() =>
            _connection.QueryScalars<string>("SELECT Name FROM PriceDay ORDER BY SpreadEurPerKWh");

        private sealed class EnergyRow
        {
            public double EnergyKWh { get; set; }
        }
    }

    /// <summary>A household from the dataset; battery fields are 0 when it has no battery, car fields null when it has no car.</summary>
    public sealed class HouseholdRow
    {
        public int ProsumerId { get; set; }
        public bool HasPv { get; set; }
        public int? BatteryModel { get; set; }
        public double? InitialChargeKWh { get; set; }
        public double CapacityKWh { get; set; }
        public double MaxChargeKw { get; set; }
        public double MaxDischargeKw { get; set; }
        public double RoundTripEfficiency { get; set; }
        public double? CarDailyEnergyKWh { get; set; }
        public int? DeparturePeriod { get; set; }
        public int? ArrivalPeriod { get; set; }
        public double? ChargerKw { get; set; }
    }

    /// <summary>The day-ahead market price in one period.</summary>
    public sealed class MarketPriceRow
    {
        public string Date { get; set; } = string.Empty;
        public double EurPerKWh { get; set; }
    }

    /// <summary>Buy (import) and sell (feed-in) price of a household in one period, €/kWh.</summary>
    public sealed class TariffRow
    {
        public double BuyEurPerKWh { get; set; }
        public double SellEurPerKWh { get; set; }
    }
}
