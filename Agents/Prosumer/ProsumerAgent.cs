using ActressMas;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.Models;
using ProsumerAuctionPlatform.Agents.Prosumer.Policy;
using ProsumerAuctionPlatform.Agents.Prosumer.Settlement;
using System;
using System.Collections.Generic;
using System.Linq;
using Serilog;
using System.Runtime.CompilerServices;

namespace ProsumerAuctionPlatform.Agents.Prosumer
{
    internal sealed class ProsumerAgent : Agent, IProsumerSettlementContext
    {
        public int ProsumerId { get; private set; } = 0;
        private double _currentLoadEnergyTotal;
        private double _currentGeneratedEnergyTotal;
        private double _currentBatteryStorageCapacity;
        // Energy settlement state.
        private double _pendingSurplusEnergy;
        private double _pendingDeficitEnergy;

        private const double GridSellPriceMultiplier = 2.0;
        private double _currentGridBuyPrice;
        private double _currentGridSellPrice;

        // Settlement channel chain.
        private readonly BatterySettlementChannel _batteryChannel;
        private readonly GridSettlementChannel _gridChannel;
        private readonly Dictionary<string, ISettlementChannel> _channelRegistry;

        // Policy
        private readonly IPolicyDecisionService _policyService;
        private readonly PolicyGuardrailValidator _guardrail;

        private double _currentBill = 0.0;

        private bool _hasLoadReading;
        private bool _hasGenerationReading;
        // Set on the first battery_soc message so settlement never runs with SOC = 0 by default.
        private bool _hasBatterySocReading;

        private DateTime _simulationTime = DateTime.MinValue;

        private readonly Dictionary<string, bool> _prosumerSetupReadiness = new Dictionary<string, bool>();
        private readonly Dictionary<string, string> _roleRegistry = new Dictionary<string, string>();
        private bool _hasStartedProsumerComponents;
        private readonly ProsumerCapabilities _capabilities;

        public ProsumerAgent() : this(new ProsumerCapabilities(true, true, true), null)
        {
        }

        public ProsumerAgent(ProsumerCapabilities capabilities) : this(capabilities, null)
        {
        }

        public ProsumerAgent(ProsumerCapabilities capabilities, IPolicyDecisionService? policyService) : base()
        {
            _capabilities = capabilities;
            _batteryChannel = new BatterySettlementChannel(this);
            _gridChannel = new GridSettlementChannel(this);
            _channelRegistry = new Dictionary<string, ISettlementChannel>
            {
                [AgentRoles.Battery] = _batteryChannel,
                [AgentRoles.Grid]    = _gridChannel,
                // [AgentRoles.Auction] = new AuctionSettlementChannel(this),  // TODO: activate for EPIC-04
                // [AgentRoles.Vpp]     = new VppSettlementChannel(this),      // TODO: activate for EPIC-05
            };
            MasLog.InfoDebug(this, "ProsumerAgent created with capabilities: {Capabilities}", capabilities);
            _policyService = policyService ?? new DeterministicPolicyDecisionService();
            _guardrail = new PolicyGuardrailValidator(_policyService, _channelRegistry.Keys);
        }

        // --- IProsumerSettlementContext ---
        bool IProsumerSettlementContext.HasBattery      => _capabilities.HasBattery;
        double IProsumerSettlementContext.BatterySOC    => _currentBatteryStorageCapacity;
        double IProsumerSettlementContext.GridBuyPrice  => _currentGridBuyPrice;
        double IProsumerSettlementContext.GridSellPrice => _currentGridSellPrice;
        void IProsumerSettlementContext.SendToRole(string role, string content) => SendToRole(role, content);
        void IProsumerSettlementContext.AddToBill(double delta) => _currentBill += delta;

        public override void Setup()
        {
            try
            {
                if (this.Name.Length > 8 && int.TryParse(this.Name.Remove(0, 8), out int id))
                {
                    ProsumerId = id;
                }
                else
                {
                    Serilog.Log.Warning("Invalid prosumer name format: {Name}", this.Name);
                }
                MasLog.Event(this, "message", "Hi - Prosumer Agent started!");

                if (_capabilities.HasLoad)
                {
                    _prosumerSetupReadiness[AgentRoles.Load] = false;
                }

                if (_capabilities.HasGenerator)
                {
                    _prosumerSetupReadiness[AgentRoles.Generator] = false;
                }

                if (_capabilities.HasBattery)
                {
                    _prosumerSetupReadiness[AgentRoles.Battery] = false;
                }

                _prosumerSetupReadiness[AgentRoles.EnergyMarket] = false;
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error setting up ProsumerAgent {AgentName}", this.Name);
                throw;
            }
        }

        public override void Act(Message message)
        {
            try
            {
                MasLog.Received(this, message, $"[{message.Sender} -> {Name}]: {message.Content}");

                if (!Utils.TryParseMessage(message.Content, out string action, out string parameters))
                {
                    MasLog.Event(this, "error", $"Failed to parse message: {message.Content}");
                    return;
                }

                LogProsumerState("Before", action, parameters);

                switch (action)
                {
                    case MessageTypes.Lifecycle.Tick:
                        HandleTick(parameters);
                        break;
                    case MessageTypes.Lifecycle.ComponentReady:
                        HandleDependencyReady(message.Sender, parameters);
                        break;
                    case MessageTypes.Market.FindProsumers:
                        HandleDependencyReady(message.Sender, AgentRoles.EnergyMarket);
                        break;
                    case MessageTypes.Battery.BatterySOC:
                        HandleBatterySOC(parameters);
                        break;
                    case MessageTypes.Readings.LoadUpdate:
                        HandleLoadUpdate(parameters);
                        break;
                    case MessageTypes.Readings.GenerationUpdate:
                        HandleGenerationUpdate(parameters);
                        break;
                    case MessageTypes.Battery.EnergyStored:
                        HandleEnergyStored(parameters);
                        break;
                    case MessageTypes.Battery.EnergyConsumed:
                        HandleEnergyConsumed(parameters);
                        break;
                    case MessageTypes.Battery.BatteryMaximumCapacity:
                        HandleBatteryAtMaximumCapacity(parameters);
                        break;
                    case MessageTypes.Market.EnergyMarketPrice:
                        HandleEnergyMarketPrice(parameters);
                        break;
                    case MessageTypes.Lifecycle.NetEnergyReady:
                        HandleNetEnergySettlement();
                        break;
                }

                LogProsumerState("After", action, parameters);
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error processing message in ProsumerAgent {AgentName}: {Message}", Name, message?.Content);
            }
        }

        private void HandleDependencyReady(string sender, string role)
        {
            _roleRegistry[role] = sender;
            if (_prosumerSetupReadiness.ContainsKey(role))
                _prosumerSetupReadiness[role] = true;

            if (_hasStartedProsumerComponents)
                return;

            bool allReady = _prosumerSetupReadiness.Values.All(r => r);
            if (allReady)
            {
                _hasStartedProsumerComponents = true;
                SendToMany(
                    _roleRegistry.Values.ToList(),
                    MessageTypes.Lifecycle.ProsumerStart);
            }
        }

        private void SendToRole(string role, string content)
        {
            if (_roleRegistry.TryGetValue(role, out string? agentName))
                Send(agentName, content);
            else
                Serilog.Log.Warning("No agent registered for role {Role} — message dropped: {Content}", role, content);
        }

        private void HandleBatterySOC(string currentBatteryStorageCapacity)
        {
            if (double.TryParse(currentBatteryStorageCapacity, out double capacity))
            {
                this._currentBatteryStorageCapacity = capacity;

                // If readings arrived before the first SOC they were held — flush them now.
                if (!_hasBatterySocReading)
                {
                    _hasBatterySocReading = true;
                    bool loadReady      = !_capabilities.HasLoad      || _hasLoadReading;
                    bool generatorReady = !_capabilities.HasGenerator || _hasGenerationReading;
                    if (loadReady && generatorReady)
                        HandleReadingsReady();
                }
            }
            else
            {
                Serilog.Log.Warning("Invalid battery SOC value: {Value}", currentBatteryStorageCapacity);
            }
        }
        private void HandleLoadUpdate(string newLoadValue)
        {
            if (double.TryParse(newLoadValue, out double loadValue))
            {
                this._currentLoadEnergyTotal += loadValue;
                _hasLoadReading = true;
                if (!_capabilities.HasGenerator || _hasGenerationReading)
                {
                    HandleReadingsReady();
                }
            }
            else
            {
                Serilog.Log.Warning("Invalid load value: {Value}", newLoadValue);
            }
        }
        private void HandleGenerationUpdate(string newGenerationValue)
        {
            if (double.TryParse(newGenerationValue, out double generationValue))
            {
                this._currentGeneratedEnergyTotal += generationValue;
                _hasGenerationReading = true;
                if (!_capabilities.HasLoad || _hasLoadReading)
                {
                    HandleReadingsReady();
                }
            }
            else
            {
                Serilog.Log.Warning("Invalid generation value: {Value}", newGenerationValue);
            }
        }

        private void HandleReadingsReady()
        {
            double netEnergy = this._currentGeneratedEnergyTotal - this._currentLoadEnergyTotal;

            if (Math.Abs(netEnergy) > double.Epsilon)
            {
                // Don't settle before we have an authoritative SOC — battery would appear empty.
                // Hold the readings; HandleBatterySOC will re-trigger once SOC arrives.
                if (_capabilities.HasBattery && !_hasBatterySocReading)
                    return;

                Send(this.Name, MessageTypes.Lifecycle.NetEnergyReady);
            }
            else
            {
                ResetEnergyWindow();
            }
        }

        private void HandleNetEnergySettlement()
        {
            if (this._currentGeneratedEnergyTotal > this._currentLoadEnergyTotal)
            {
                double excessEnergy = this._currentGeneratedEnergyTotal - this._currentLoadEnergyTotal;
                _pendingSurplusEnergy += excessEnergy;
                RunSurplusChain(_pendingSurplusEnergy);
            }
            else if (this._currentGeneratedEnergyTotal < this._currentLoadEnergyTotal)
            {
                double energyDeficit = this._currentLoadEnergyTotal - this._currentGeneratedEnergyTotal;
                _pendingDeficitEnergy += energyDeficit;
                RunDeficitChain(_pendingDeficitEnergy);
            }

            ResetEnergyWindow();
        }

        private void HandleEnergyStored(string energyTriedToStore)
        {
            if (double.TryParse(energyTriedToStore, out double energyStored))
            {
                // SOC is maintained by the battery agent and delivered via battery_soc messages.
                _pendingSurplusEnergy = Math.Max(0, _pendingSurplusEnergy - energyStored);
                _batteryChannel.OnSurplusConfirmed(energyStored);
            }
            else
            {
                Serilog.Log.Warning("Invalid energy stored value: {Value}", energyTriedToStore);
            }
        }

        private void HandleEnergyConsumed(string consumedEnergyValue)
        {
            if (!double.TryParse(consumedEnergyValue, out double consumedEnergy))
            {
                Serilog.Log.Warning("Invalid energy consumed value: {Value}", consumedEnergyValue);
                return;
            }

            if (_pendingDeficitEnergy <= 0)
            {
                return;
            }

            // SOC is maintained by the battery agent and delivered via battery_soc messages.
            _pendingDeficitEnergy = Math.Max(0, _pendingDeficitEnergy - consumedEnergy);
            _batteryChannel.OnDeficitConfirmed(consumedEnergy);

            // If battery could not satisfy the full requested amount, buy the shortfall from grid.
            double shortfall = _batteryChannel.OutstandingConsumeRequest;
            if (shortfall > 0)
            {
                _gridChannel.TrySettleDeficit(shortfall);
                _pendingDeficitEnergy = Math.Max(0, _pendingDeficitEnergy - shortfall);
                _batteryChannel.ClearOutstandingDeficit();
            }

            // Re-evaluate policy with current state before continuing the chain (context may
            // have changed since NetEnergyReady — important for future AI policy modes).
            RunDeficitChain(_pendingDeficitEnergy);
        }

        private void HandleBatteryAtMaximumCapacity(string capacityDifference)
        {
            if (double.TryParse(capacityDifference, out double overflowEnergy))
            {
                if (overflowEnergy > 0)
                {
                    _batteryChannel.OnSurplusOverflow(overflowEnergy);
                    _pendingSurplusEnergy = Math.Max(0, _pendingSurplusEnergy - overflowEnergy);
                    _gridChannel.TrySettleSurplus(overflowEnergy);
                }

                // Re-evaluate policy with current state before continuing the chain (context may
                // have changed since NetEnergyReady — important for future AI policy modes).
                RunSurplusChain(_pendingSurplusEnergy);
            }
            else
            {
                Serilog.Log.Warning("Invalid capacity difference value: {Value}", capacityDifference);
            }
        }

        private void HandleEnergyMarketPrice(string gridEnergyPrice)
        {
            if (double.TryParse(gridEnergyPrice, out double price))
            {
                this._currentGridBuyPrice = price;
                this._currentGridSellPrice = this._currentGridBuyPrice * GridSellPriceMultiplier;
            }
            else
            {
                Serilog.Log.Warning("Invalid grid energy price: {Value}", gridEnergyPrice);
            }
        }

        private void HandleTick(string parameters)
        {
            if (Utils.TryParseTickMessage(parameters, out _, out DateTime simulationTime))
                _simulationTime = simulationTime;
        }

        private DecisionContext BuildDecisionContext() => new DecisionContext
        {
            ProsumerId           = ProsumerId,
            HasBattery           = _capabilities.HasBattery,
            HasGenerator         = _capabilities.HasGenerator,
            HasLoad              = _capabilities.HasLoad,
            PendingSurplusEnergy = _pendingSurplusEnergy,
            PendingDeficitEnergy = _pendingDeficitEnergy,
            BatterySOC           = _currentBatteryStorageCapacity,
            GridBuyPrice         = _currentGridBuyPrice,
            GridSellPrice        = _currentGridSellPrice,
            SimulationTime       = _simulationTime,
        };

        private void ResetEnergyWindow()
        {
            this._currentGeneratedEnergyTotal = 0.0;
            this._currentLoadEnergyTotal = 0.0;
            _hasLoadReading = false;
            _hasGenerationReading = false;
        }

        private void RunSurplusChain(double amount)
        {
            if (amount <= double.Epsilon) return;
            var ctx = BuildDecisionContext();
            var decision = _guardrail.ValidateOrFallback(_policyService.Decide(ctx), ctx, Name);
            double remaining = amount;
            foreach (var role in decision.SurplusChannelOrder)
            {
                if (remaining <= double.Epsilon) break;
                if (!_channelRegistry.TryGetValue(role, out var channel))
                {
                    Serilog.Log.Warning("Settlement channel not found for role {Role} — skipping", role);
                    continue;
                }
                if (!channel.IsAvailable) continue;
                if (channel.HasPendingSurplusRequest) break; // async in-flight — wait for confirmation
                double dispatched = channel.TrySettleSurplus(remaining);
                remaining = Math.Max(0, remaining - dispatched);
            }
        }

        private void RunDeficitChain(double amount)
        {
            if (amount <= double.Epsilon) return;
            var ctx = BuildDecisionContext();
            var decision = _guardrail.ValidateOrFallback(_policyService.Decide(ctx), ctx, Name);
            double remaining = amount;
            foreach (var role in decision.DeficitChannelOrder)
            {
                if (remaining <= double.Epsilon) break;
                if (!_channelRegistry.TryGetValue(role, out var channel))
                {
                    Serilog.Log.Warning("Settlement channel not found for role {Role} — skipping", role);
                    continue;
                }
                if (!channel.IsAvailable) continue;
                if (channel.HasPendingDeficitRequest) break; // async in-flight — wait for confirmation
                double dispatched = channel.TrySettleDeficit(remaining);
                remaining = Math.Max(0, remaining - dispatched);
            }
        }

        private void LogProsumerState(string phase, string action, string parameters)
        {
            var (batteryStore, batteryConsume) = _batteryChannel.LogSnapshot();
            MasLog.InfoDebug(
                this,
                "debug",
                $"{phase} {action} {parameters}: load {_currentLoadEnergyTotal}; generation {_currentGeneratedEnergyTotal}; battery_soc {_currentBatteryStorageCapacity}; pending surplus {_pendingSurplusEnergy}; pending deficit {_pendingDeficitEnergy}; outstanding store {batteryStore}; outstanding consume {batteryConsume}; bill {_currentBill}");
        }
    }
}
