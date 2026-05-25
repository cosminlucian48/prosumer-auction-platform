using ActressMas;
using ProsumerAuctionPlatform.Constants;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    internal sealed class ProsumerBatteryAgent : Agent
    {
        private readonly string _myProsumerName;
        private double _currentCapacity; // storage value as WH.   1kwh of generated energy = 1 000 wh
        private readonly double _maximumCapacity;
        private readonly double _chargingEfficiency;
        private readonly double _dischargingEfficiency;

        public ProsumerBatteryAgent(
            string prosumerName,
            double initialStateOfChargePercent,
            double maximumCapacity,
            double chargingEfficiency,
            double dischargingEfficiency)
        {
            _myProsumerName = prosumerName;
            
            _maximumCapacity = maximumCapacity;
            _chargingEfficiency = chargingEfficiency;
            _dischargingEfficiency = dischargingEfficiency;
            _currentCapacity = _maximumCapacity * Math.Clamp(initialStateOfChargePercent, 0.0, 1.0);
        }

        public override void Setup()
        {
            MasLog.Event(this, "message", "Hi - Prosumer Battery started!");
            Send(_myProsumerName, $"{MessageTypes.Lifecycle.ComponentReady} {AgentRoles.Battery}");
        }

        public override void Act(Message message)
        {
            try
            {
                MasLog.Received(this, message, $"[{message.Sender} -> {Name}]: {message.Content}");

                if (!Utils.TryParseMessage(message.Content, out var action, out var parameters))
                {
                    MasLog.Event(this, "error", $"Failed to parse message: {message.Content}");
                    return;
                }

                LogBatteryState("Before", action, parameters);

                switch (action)
                {
                    case MessageTypes.Lifecycle.ProsumerStart:
                        HandleProsumerStart();
                        break;
                    case MessageTypes.Battery.StoreEnergy:
                        HandleStoreEnergy(parameters);
                        break;
                    case MessageTypes.Battery.ConsumeEnergy:
                        HandleConsumeEnergy(parameters);
                        break;
                }

                LogBatteryState("After", action, parameters);
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error processing message in ProsumerBatteryAgent {AgentName}: {Message}", Name, message?.Content);
            }
        }

        private void HandleStoreEnergy(string parameters)
        {
            if (!double.TryParse(parameters, out double energyToStore))
            {
                Serilog.Log.Warning("Invalid energy to store value: {Value}", parameters);
                return;
            }

            if (energyToStore <= 0)
                return;

            double availableCapacity = _maximumCapacity - _currentCapacity;

            // Apply charging efficiency: only η_c of dispatched energy enters storage.
            double storageEquivalent = energyToStore * _chargingEfficiency;
            double energyActuallyStored = Math.Min(availableCapacity, storageEquivalent);
            _currentCapacity += energyActuallyStored;

            // Always broadcast the authoritative SOC after any state change.
            SendBatterySocUpdate();

            // Report in input-energy units so the prosumer clears the correct surplus amount.
            double inputConsumed = energyActuallyStored / _chargingEfficiency;
            if (inputConsumed > double.Epsilon)
                Send(_myProsumerName, $"{MessageTypes.Battery.EnergyStored} {inputConsumed}");

            // Overflow: surplus that could not be absorbed, in input-energy units.
            double overflow = energyToStore - inputConsumed;
            if (overflow > double.Epsilon)
                Send(_myProsumerName, $"{MessageTypes.Battery.BatteryMaximumCapacity} {overflow}");
        }

        private void HandleProsumerStart()
        {
            SendBatterySocUpdate();
        }

        private void HandleConsumeEnergy(string parameters)
        {
            if (!double.TryParse(parameters, out double energyToConsume))
            {
                Serilog.Log.Warning("Invalid energy to consume value: {Value}", parameters);
                return;
            }

            if (energyToConsume <= 0)
            {
                Serilog.Log.Warning("Received ConsumeEnergy request with non-positive value {Value} — ignoring", energyToConsume);
                return;
            }

            // Apply discharging efficiency: delivering X Wh requires withdrawing X / η_d Wh from storage.
            double maxDeliverable = _currentCapacity * _dischargingEfficiency;
            double energyDelivered = Math.Min(maxDeliverable, energyToConsume);
            double storageWithdrawn = energyDelivered / _dischargingEfficiency;

            _currentCapacity = Math.Max(0, _currentCapacity - storageWithdrawn);

            // Always broadcast the authoritative SOC after any state change.
            SendBatterySocUpdate();

            Send(_myProsumerName, $"{MessageTypes.Battery.EnergyConsumed} {energyDelivered}");
        }

        private void SendBatterySocUpdate()
        {
            Send(_myProsumerName, $"{MessageTypes.Battery.BatterySOC} {_currentCapacity}");
        }

        private void LogBatteryState(string phase, string action, string parameters)
        {
            double socPct = _maximumCapacity > 0 ? _currentCapacity / _maximumCapacity : 0;
            MasLog.InfoDebug(
                this,
                "debug",
                $"{phase} {action} {parameters}: capacity {_currentCapacity}; max {_maximumCapacity}; soc_pct {socPct:P1}; charge_eff {_chargingEfficiency}; discharge_eff {_dischargingEfficiency}");
        }
    }
}
