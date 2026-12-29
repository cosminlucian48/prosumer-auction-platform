using System;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.Services;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    /// <summary>
    /// The household's electric car. In the baseline nobody coordinates it: it charges at full power
    /// from the moment it comes home until the trip's energy is back. It reports what it takes in each
    /// tick, like the load does.
    /// </summary>
    internal sealed class ProsumerCarAgent : ProsumerReadingAgent
    {
        private readonly CarSpec _car;
        private double _missing; // kWh still to charge for the last trip

        public ProsumerCarAgent(string prosumerName, CarSpec car) : base(prosumerName)
        {
            _car = car;
            _missing = car.MissingAtMidnight;
        }

        protected override string ReadingType => MessageTypes.Readings.Car;

        // Called once per tick, in order, which is what makes the running remainder correct.
        protected override double? Read(int period)
        {
            if (period == _car.ArrivalPeriod)
                _missing += _car.DailyEnergyKWh;
            if (!_car.IsHome(period))
                return 0;

            double taken = Math.Min(_missing, _car.MaxPerTick);
            _missing -= taken;
            return taken;
        }
    }
}
