using System;
using System.Collections.Generic;
using System.Linq;
using ActressMas;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.DatabaseConnections;
using ProsumerAuctionPlatform.Services;

namespace ProsumerAuctionPlatform.Agents.Grid
{
    /// <summary>
    /// The energy network. Receives each prosumer's <c>grid_exchange n import export</c> and bills it
    /// with the prosumer's own tariff for tick n's period (table Tariff): imports cost the buy price,
    /// exports earn the feed-in (sell) price. A positive bill means the prosumer pays.
    /// </summary>
    internal sealed class GridAgent : Agent
    {
        private readonly int _prosumerCount;
        private readonly RunRecorder _recorder;
        private readonly Dictionary<string, Account> _accounts = new();
        private readonly Dictionary<int, TickTotals> _ticks = new();
        private int _completeTicks;

        public GridAgent(int prosumerCount, RunRecorder recorder)
        {
            _prosumerCount = prosumerCount;
            _recorder = recorder;
        }

        public override void Act(Message message)
        {
            try
            {
                if (!Utils.TryParseMessage(message.Content, out var action, out var parameters) ||
                    action != MessageTypes.Grid.Exchange)
                    return;

                MasLog.Received(this, message, $"[{message.Sender} -> {Name}]: {message.Content}");
                if (!Utils.TryParseTickValues(parameters, 2, out int tick, out double[] values))
                {
                    Serilog.Log.Warning("{Agent}: invalid exchange {Message}", Name, message.Content);
                    return;
                }

                Settle(message.Sender, tick, import: values[0], export: values[1]);
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error in {Agent} handling {Message}", Name, message.Content);
            }
        }

        private void Settle(string prosumer, int tick, double import, double export)
        {
            TariffRow tariff = TariffFor(prosumer, tick);
            double cost = import * tariff.BuyEurPerKWh - export * tariff.SellEurPerKWh;

            if (!_accounts.TryGetValue(prosumer, out var account))
                _accounts[prosumer] = account = new Account();
            account.Import += import;
            account.Export += export;
            account.Bill += cost;
            _recorder.RecordCost(prosumer, tick, cost);

            if (!_ticks.TryGetValue(tick, out var totals))
                _ticks[tick] = totals = new TickTotals();
            totals.Reports++;
            totals.Import += import;
            totals.Export += export;

            if (totals.Reports == _prosumerCount)
            {
                _completeTicks++;
                _ticks.Remove(tick);
                MasLog.InfoDebug(this, "tick",
                    $"Tick {tick} ({Utils.TimeOfDay(tick)}): import {totals.Import:F3} kWh, export {totals.Export:F3} kWh");
            }
        }

        /// <summary>The prosumer's tariff (€/kWh) in the tick's period; zero prices with a warning if missing.</summary>
        private TariffRow TariffFor(string prosumer, int tick)
        {
            int period = Utils.Period(tick);
            // Known limitation: a blocking database read inside the turn (see docs/backlog.md).
            TariffRow? tariff = AgentNames.TryGetProsumerId(prosumer, out int prosumerId)
                ? DatabaseConnection.Instance.GetTariff(prosumerId, period)
                : null;
            if (tariff == null)
                Serilog.Log.Warning("{Agent}: no tariff for {Prosumer} in period {Period}; using 0", Name, prosumer, period);
            return tariff ?? new TariffRow();
        }

        /// <summary>Logs every prosumer's bill and the network totals; warns if ticks are incomplete.</summary>
        public void LogSummary(int expectedTicks)
        {
            if (_completeTicks < expectedTicks)
                Serilog.Log.Warning("Grid: only {Complete} of {Expected} ticks were fully reported", _completeTicks, expectedTicks);

            foreach (var (prosumer, account) in _accounts.OrderBy(a => a.Key, StringComparer.Ordinal))
            {
                Serilog.Log.Debug(
                    "Grid bill {Prosumer}: import {Import:F3} kWh, export {Export:F3} kWh, bill {Bill:F4}",
                    prosumer, account.Import, account.Export, account.Bill);
            }

            Serilog.Log.Information(
                "Grid summary: {Complete}/{Expected} ticks, total import {Import:F3} kWh, total export {Export:F3} kWh, " +
                "net from grid {Net:F3} kWh, total billed {Bill:F4}",
                _completeTicks, expectedTicks,
                _accounts.Values.Sum(a => a.Import), _accounts.Values.Sum(a => a.Export),
                _accounts.Values.Sum(a => a.Import - a.Export), _accounts.Values.Sum(a => a.Bill));
        }

        private sealed class Account
        {
            public double Import, Export, Bill;
        }

        private sealed class TickTotals
        {
            public int Reports;
            public double Import, Export;
        }
    }
}
