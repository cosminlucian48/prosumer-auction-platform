using System;
using System.Collections.Generic;
using System.Linq;
using ProsumerAuctionPlatform.DatabaseConnections;

namespace ProsumerAuctionPlatform.Services
{
    /// <summary>
    /// The day-ahead market prices a run uses (€/kWh per 15-minute period). Read once before the run, so
    /// no agent has to query the database for them. A run of several days repeats the same price day,
    /// like the rest of the data. Which days exist, and why: ADR-009.
    /// </summary>
    internal sealed class MarketDay
    {
        private readonly double[] _prices;

        private MarketDay(string name, string date, double[] prices)
        {
            Name = name;
            Date = date;
            _prices = prices;
        }

        /// <summary>The price day's name, e.g. "median-spread".</summary>
        public string Name { get; }

        /// <summary>The calendar day the prices come from (yyyy-MM-dd, Portuguese time).</summary>
        public string Date { get; }

        public double PriceAt(int tick) => _prices[Utils.Period(tick)];

        /// <summary>
        /// What one kWh in a battery is worth at the end of a run: the cost of putting it back at the
        /// day's cheapest price, including charging losses. With this price, draining or filling
        /// batteries gains nothing by itself (ADR-009).
        /// </summary>
        public double RefillPrice(double chargingEfficiency) => _prices.Min() / chargingEfficiency;

        public static MarketDay Load(string name)
        {
            List<MarketPriceRow> rows = DatabaseConnection.Instance.GetMarketPrices(name);
            if (rows.Count == 0)
                throw new InvalidOperationException(
                    $"Config error: Simulation:PriceDay '{name}' is not in the database; " +
                    $"available: {string.Join(", ", DatabaseConnection.Instance.GetPriceDayNames())}.");
            if (rows.Count != Utils.TicksPerDay)
                throw new InvalidOperationException(
                    $"Price day '{name}' has {rows.Count} prices instead of {Utils.TicksPerDay}; rebuild with `mise run data`.");
            return new MarketDay(name, rows[0].Date, rows.Select(r => r.EurPerKWh).ToArray());
        }
    }
}
