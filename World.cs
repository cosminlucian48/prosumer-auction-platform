using System;
using System.Collections.Generic;
using System.Linq;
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
        private readonly RunRecorder _recorder;
        private readonly List<ProsumerAgent> _prosumers = new();

        public World(SimulationSettings settings, IReadOnlyList<HouseholdSpec> households, RunRecorder recorder)
            : base(
                noTurns: settings.TotalTicks + DrainTurns,
                delayAfterTurn: settings.Simulation.DelayAfterTurnMs,
                randomOrder: false,
                parallel: false)
        {
            _totalTicks = settings.TotalTicks;

            _recorder = recorder;
            _grid = new GridAgent(households.Count, recorder);
            Add(_grid, AgentNames.Grid);
            Add(new TickAgent(settings.TotalTicks), AgentNames.Tick);

            foreach (var household in households)
                AddProsumer(household);
        }

        private void AddProsumer(HouseholdSpec prosumer)
        {
            var agent = new ProsumerAgent(prosumer, _recorder);
            _prosumers.Add(agent);
            Add(agent, prosumer.Name);

            if (prosumer.Capabilities.HasLoad)
                Add(new ProsumerLoadAgent(prosumer.Name), AgentNames.GetLoadName(prosumer.Name));

            if (prosumer.Capabilities.HasGenerator)
                Add(new ProsumerGeneratorAgent(prosumer.Name), AgentNames.GetGeneratorName(prosumer.Name));

            if (prosumer.Car != null)
                Add(new ProsumerCarAgent(prosumer.Name, prosumer.Car), AgentNames.GetCarName(prosumer.Name));

            if (prosumer.Battery != null)
                Add(new ProsumerBatteryAgent(prosumer.Name, prosumer.Battery),
                    AgentNames.GetBatteryName(prosumer.Name));
        }

        public override void SimulationFinished()
        {
            int balanced = _prosumers.Count(p => p.LogSummary());
            var totals = _prosumers.Select(p => p.Totals).ToList();
            Serilog.Log.Information(
                "Community: {Households} households, load {Load:F1} kWh, cars {Car:F1} kWh, generation {Generation:F1} kWh, " +
                "battery in {BatteryIn:F1} / out {BatteryOut:F1} kWh, import {Import:F1} kWh, export {Export:F1} kWh",
                _prosumers.Count, totals.Sum(t => t.Load), totals.Sum(t => t.Car), totals.Sum(t => t.Generation),
                totals.Sum(t => t.BatteryIn), totals.Sum(t => t.BatteryOut), totals.Sum(t => t.Import), totals.Sum(t => t.Export));
            if (balanced == _prosumers.Count)
                Serilog.Log.Information("Energy balance OK for all {Households} households", balanced);
            else
                Serilog.Log.Error("Energy balance FAILED for {Failed} of {Households} households",
                    _prosumers.Count - balanced, _prosumers.Count);

            _grid.LogSummary(_totalTicks);
        }
    }
}
