using System;
using System.Collections.Generic;
using ActressMas;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.Services;

namespace ProsumerAuctionPlatform.Agents.Prosumer
{
    /// <summary>
    /// A household. For every tick it collects the load, car and generation readings from its
    /// component agents, then settles the net energy: a surplus charges the battery and the rest is exported;
    /// a deficit discharges the battery and the rest is imported. The result goes to the grid as
    /// <c>grid_exchange n import export</c>.
    /// Ticks are settled strictly in order, with at most one battery request in flight.
    /// </summary>
    internal sealed class ProsumerAgent : Agent
    {
        private const double Epsilon = 1e-9;

        private readonly CapabilitySettings _capabilities;
        private readonly bool _hasCar;
        private readonly RunRecorder _recorder;
        private readonly Dictionary<int, Readings> _readings = new();
        private int _nextTick;
        private (double Load, double Car, double Generation) _settling; // readings of _nextTick while it is being settled
        private double? _awaitingBatteryForNet; // net energy of _nextTick while the battery answers
        private double _batteryCharge;         // last state of charge the battery reported, for the recorder

        // Totals for the end-of-run summary (kWh).
        private double _totalLoad, _totalCar, _totalGeneration, _totalImport, _totalExport, _totalBatteryIn, _totalBatteryOut;

        public ProsumerAgent(HouseholdSpec household, RunRecorder recorder)
        {
            _capabilities = household.Capabilities;
            _hasCar = household.Car != null;
            _batteryCharge = household.Battery?.InitialChargeKWh ?? 0;
            _recorder = recorder;
        }

        public int SettledTicks => _nextTick;

        public override void Act(Message message)
        {
            try
            {
                if (!Utils.TryParseMessage(message.Content, out var action, out var parameters) || action == MessageTypes.Tick)
                    return;

                MasLog.Received(this, message, $"[{message.Sender} -> {Name}]: {message.Content}");
                switch (action)
                {
                    case MessageTypes.Readings.Load:
                    case MessageTypes.Readings.Generation:
                    case MessageTypes.Readings.Car:
                        if (Utils.TryParseTickValues(parameters, 1, out int tick, out double[] reading))
                            Record(tick, action, reading[0]);
                        break;

                    case MessageTypes.Battery.Charged:
                    case MessageTypes.Battery.Discharged:
                        if (Utils.TryParseTickValues(parameters, 2, out int batteryTick, out double[] reply))
                            OnBatteryReply(batteryTick, reply[0], stateOfCharge: reply[1]);
                        break;
                }

                SettleReadyTicks();
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error in {Agent} handling {Message}", Name, message.Content);
            }
        }

        private void Record(int tick, string action, double value)
        {
            if (!_readings.TryGetValue(tick, out var readings))
                _readings[tick] = readings = new Readings();

            if (action == MessageTypes.Readings.Load)
                readings.Load = value;
            else if (action == MessageTypes.Readings.Car)
                readings.Car = value;
            else
                readings.Generation = value;
        }

        private void SettleReadyTicks()
        {
            while (_awaitingBatteryForNet == null &&
                   _readings.TryGetValue(_nextTick, out var readings) &&
                   (!_capabilities.HasLoad || readings.Load.HasValue) &&
                   (!_hasCar || readings.Car.HasValue) &&
                   (!_capabilities.HasGenerator || readings.Generation.HasValue))
            {
                _readings.Remove(_nextTick);
                double load = readings.Load ?? 0;
                double generation = readings.Generation ?? 0;
                double car = readings.Car ?? 0;
                _settling = (load, car, generation);
                _totalLoad += load;
                _totalCar += car;
                _totalGeneration += generation;

                double net = generation - load - car; // to the household, the car is one more load
                if (_capabilities.HasBattery && Math.Abs(net) > Epsilon)
                {
                    // Ask the battery first; the tick is finished in OnBatteryReply.
                    _awaitingBatteryForNet = net;
                    string request = net > 0 ? MessageTypes.Battery.Charge : MessageTypes.Battery.Discharge;
                    Send(AgentNames.GetBatteryName(Name), $"{request} {_nextTick} {Utils.Num(Math.Abs(net))}");
                    return;
                }

                FinishTick(net, batteryEnergy: 0);
            }
        }

        private void OnBatteryReply(int tick, double batteryEnergy, double stateOfCharge)
        {
            if (_awaitingBatteryForNet is not double net || tick != _nextTick)
            {
                Serilog.Log.Warning("{Agent}: unexpected battery reply for tick {Tick}", Name, tick);
                return;
            }

            _awaitingBatteryForNet = null;
            _batteryCharge = stateOfCharge;
            FinishTick(net, batteryEnergy);
        }

        /// <summary>
        /// Settles <see cref="_nextTick"/>. <paramref name="batteryEnergy"/> is what the battery took
        /// (surplus) or delivered (deficit); the remainder goes to or comes from the grid.
        /// </summary>
        private void FinishTick(double net, double batteryEnergy)
        {
            var (load, car, generation) = _settling;
            double import = 0, export = 0;
            if (net > 0)
            {
                _totalBatteryIn += batteryEnergy;
                export = Math.Max(0, net - batteryEnergy);
            }
            else if (net < 0)
            {
                _totalBatteryOut += batteryEnergy;
                import = Math.Max(0, -net - batteryEnergy);
            }

            _totalImport += import;
            _totalExport += export;
            _recorder.RecordSettlement(Name, _nextTick, new HouseholdTick(
                load, car, generation, BatteryIn: net > 0 ? batteryEnergy : 0, BatteryOut: net < 0 ? batteryEnergy : 0,
                _batteryCharge, import, export));
            Send(AgentNames.Grid, $"{MessageTypes.Grid.Exchange} {_nextTick} {Utils.Num(import)} {Utils.Num(export)}");
            _nextTick++;
        }

        /// <summary>
        /// Logs this prosumer's totals and checks that the energy adds up:
        /// generation − load − car = (export − import) + (into battery − out of battery).
        /// </summary>
        public EnergyTotals Totals => new(_totalLoad, _totalCar, _totalGeneration, _totalBatteryIn, _totalBatteryOut, _totalImport, _totalExport);

        /// <summary>Logs this prosumer's totals (Debug) and returns whether its energy balances.</summary>
        public bool LogSummary()
        {
            double imbalance = Totals.Imbalance;
            bool balanced = Math.Abs(imbalance) < 1e-6;

            Serilog.Log.Debug(
                "Summary {Prosumer}: ticks {Ticks}, load {Load:F3} kWh, car {Car:F3} kWh, generation {Generation:F3} kWh, " +
                "battery in {BatteryIn:F3} / out {BatteryOut:F3} kWh, import {Import:F3} kWh, export {Export:F3} kWh, " +
                "energy balance {Balance} (imbalance {Imbalance:E2})",
                Name, _nextTick, _totalLoad, _totalCar, _totalGeneration, _totalBatteryIn, _totalBatteryOut,
                _totalImport, _totalExport, balanced ? "OK" : "FAILED", imbalance);
            return balanced;
        }

        /// <summary>A prosumer's energy totals for a run (kWh).</summary>
        public sealed record EnergyTotals(double Load, double Car, double Generation, double BatteryIn, double BatteryOut, double Import, double Export)
        {
            /// <summary>generation − load − car − (export − import) − (into battery − out of battery); 0 when balanced.</summary>
            public double Imbalance => (Generation - Load - Car) - (Export - Import) - (BatteryIn - BatteryOut);
        }

        private sealed class Readings
        {
            public double? Load;
            public double? Car;
            public double? Generation;
        }
    }
}
