using System;
using ActressMas;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.Services;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    /// <summary>
    /// The prosumer's battery. Owns the state of charge (kWh) and answers every request with one reply:
    /// <list type="bullet">
    /// <item><c>charge n kWh</c> → <c>charged n accepted soc</c>: <c>accepted</c> is the surplus taken in;
    /// only <c>accepted × ChargingEfficiency</c> ends up stored.</item>
    /// <item><c>discharge n kWh</c> → <c>discharged n delivered soc</c>: delivering X takes
    /// <c>X / DischargingEfficiency</c> out of storage.</item>
    /// </list>
    /// Power limits cap the energy per tick: <c>MaxChargeKw × 0.25 h</c> taken in,
    /// <c>MaxDischargeKw × 0.25 h</c> delivered.
    /// </summary>
    internal sealed class ProsumerBatteryAgent : Agent
    {
        private readonly string _prosumerName;
        private readonly double _capacity;
        private readonly double _chargingEfficiency;
        private readonly double _dischargingEfficiency;
        private readonly double _maxChargePerTick;
        private readonly double _maxDischargePerTick;
        private double _stateOfCharge;

        public ProsumerBatteryAgent(string prosumerName, BatterySettings battery)
        {
            _prosumerName = prosumerName;
            _capacity = battery.MaximumCapacity;
            _chargingEfficiency = battery.ChargingEfficiency;
            _dischargingEfficiency = battery.DischargingEfficiency;
            _stateOfCharge = battery.MaximumCapacity * battery.InitialStateOfChargePercent;
            double hoursPerTick = Utils.MinutesPerTick / 60.0;
            _maxChargePerTick = battery.MaxChargeKw * hoursPerTick ?? double.PositiveInfinity;
            _maxDischargePerTick = battery.MaxDischargeKw * hoursPerTick ?? double.PositiveInfinity;
        }

        public override void Act(Message message)
        {
            try
            {
                if (!Utils.TryParseMessage(message.Content, out var action, out var parameters))
                    return;

                if (action is not (MessageTypes.Battery.Charge or MessageTypes.Battery.Discharge))
                    return; // ticks and anything else are not for the battery

                MasLog.Received(this, message, $"[{message.Sender} -> {Name}]: {message.Content}");
                if (!Utils.TryParseTickValues(parameters, 1, out int tick, out double[] values) || values[0] < 0)
                {
                    Serilog.Log.Warning("{Agent}: invalid request {Message}", Name, message.Content);
                    return;
                }

                if (action == MessageTypes.Battery.Charge)
                {
                    double accepted = Charge(values[0]);
                    Send(_prosumerName, $"{MessageTypes.Battery.Charged} {tick} {Utils.Num(accepted)} {Utils.Num(_stateOfCharge)}");
                }
                else
                {
                    double delivered = Discharge(values[0]);
                    Send(_prosumerName, $"{MessageTypes.Battery.Discharged} {tick} {Utils.Num(delivered)} {Utils.Num(_stateOfCharge)}");
                }
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error in {Agent} handling {Message}", Name, message.Content);
            }
        }

        /// <summary>Takes in up to <paramref name="surplus"/>; returns the surplus actually accepted.</summary>
        private double Charge(double surplus)
        {
            double input = Math.Min(surplus, _maxChargePerTick);
            double stored = Math.Min(_capacity - _stateOfCharge, input * _chargingEfficiency);
            _stateOfCharge += stored;
            return stored / _chargingEfficiency;
        }

        /// <summary>Delivers up to <paramref name="demand"/>; returns the energy actually delivered.</summary>
        private double Discharge(double demand)
        {
            double delivered = Math.Min(Math.Min(demand, _maxDischargePerTick), _stateOfCharge * _dischargingEfficiency);
            _stateOfCharge = Math.Max(0, _stateOfCharge - delivered / _dischargingEfficiency);
            return delivered;
        }
    }
}
