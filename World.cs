using System.Collections.Generic;
using ActressMas;
using ProsumerAuctionPlatform.Agents.Grid;
using ProsumerAuctionPlatform.Agents.Prosumer;
using ProsumerAuctionPlatform.Agents.Prosumer.Components;
using ProsumerAuctionPlatform.Agents.Support;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.Services;

namespace ProsumerAuctionPlatform
{
    /// <summary>
    /// The simulation environment: the grid, the clock and every prosumer with its component agents.
    /// Runs sequentially in insertion order, so a run is deterministic. The run lasts all ticks plus
    /// a few extra turns for the last messages to arrive, then logs the summaries.
    /// </summary>
    internal sealed class World : EnvironmentMas
    {
        private const int DrainTurns = 10;

        private readonly int _totalTicks;
        private readonly GridAgent _grid;
        private readonly List<ProsumerAgent> _prosumers = new();

        public World(SimulationSettings settings)
            : base(
                noTurns: settings.TotalTicks + DrainTurns,
                delayAfterTurn: settings.Simulation.DelayAfterTurnMs,
                randomOrder: false,
                parallel: false)
        {
            _totalTicks = settings.TotalTicks;

            _grid = new GridAgent(settings.Prosumers.Count, settings.Simulation.FeedInPriceFactor);
            Add(_grid, AgentNames.Grid);
            Add(new TickAgent(settings.TotalTicks), AgentNames.Tick);

            foreach (var prosumer in settings.Prosumers)
                AddProsumer(prosumer, settings.Battery);
        }

        private void AddProsumer(ProsumerSettings prosumer, BatterySettings batteryDefaults)
        {
            var agent = new ProsumerAgent(prosumer.Capabilities);
            _prosumers.Add(agent);
            Add(agent, prosumer.Name);

            if (prosumer.Capabilities.HasLoad)
                Add(new ProsumerLoadAgent(prosumer.Name), AgentNames.GetLoadName(prosumer.Name));

            if (prosumer.Capabilities.HasGenerator)
                Add(new ProsumerGeneratorAgent(prosumer.Name), AgentNames.GetGeneratorName(prosumer.Name));

            if (prosumer.Capabilities.HasBattery)
                Add(new ProsumerBatteryAgent(prosumer.Name, prosumer.BatteryFor(batteryDefaults)),
                    AgentNames.GetBatteryName(prosumer.Name));
        }

        public override void SimulationFinished()
        {
            foreach (var prosumer in _prosumers)
                prosumer.LogSummary();

            _grid.LogSummary(_totalTicks);
        }
    }
}
