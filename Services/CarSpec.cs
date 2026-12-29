using System;

namespace ProsumerAuctionPlatform.Services
{
    /// <summary>
    /// A household's electric car. Every day it makes the same trip and has to regain that trip's energy
    /// while it is at home. The day is treated as a circle: what the evening can't deliver is delivered
    /// the next morning before departure.
    /// </summary>
    /// <param name="DailyEnergyKWh">Energy the car takes from the household per day, charging losses included.</param>
    /// <param name="DeparturePeriod">First period (0–95) in which the car is away.</param>
    /// <param name="ArrivalPeriod">First period (0–95) in which it is back.</param>
    /// <param name="ChargerKw">Power of the charger at home. Cars never deliver energy back.</param>
    public sealed record CarSpec(double DailyEnergyKWh, int DeparturePeriod, int ArrivalPeriod, double ChargerKw)
    {
        public bool IsHome(int period) => period < DeparturePeriod || period >= ArrivalPeriod;

        /// <summary>The most the charger can deliver in one tick (kWh).</summary>
        public double MaxPerTick => ChargerKw * Utils.MinutesPerTick / 60.0;

        /// <summary>
        /// What is still missing at midnight when the car charges at full power from its arrival on.
        /// A run starts with this, because the day before was the same.
        /// </summary>
        public double MissingAtMidnight => Math.Max(0, DailyEnergyKWh - (Utils.TicksPerDay - ArrivalPeriod) * MaxPerTick);
    }
}
