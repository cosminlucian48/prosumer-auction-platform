using System;
using System.Collections.Generic;
using System.Linq;
using ActressMas;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.DatabaseConnections;

namespace ProsumerAuctionPlatform.Agents.Grid
{
    /// <summary>
    /// The energy network. Receives each prosumer's <c>grid_exchange n import export</c> and bills it
    /// at tick n's market price (table EnergyMarketPrices): imports cost <c>price</c>, exports earn
    /// <c>price × feedInPriceFactor</c>. A positive bill means the prosumer pays.
    /// </summary>
    internal sealed class GridAgent : Agent
    {
        private readonly int _prosumerCount;
        private readonly double _feedInPriceFactor;
        private readonly Dictionary<string, Account> _accounts = new();
        private readonly Dictionary<int, TickTotals> _ticks = new();
        private readonly Dictionary<string, double> _priceBySlot = new();
        private int _completeTicks;

        public GridAgent(int prosumerCount, double feedInPriceFactor)
        {
            _prosumerCount = prosumerCount;
            _feedInPriceFactor = feedInPriceFactor;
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
            double price = PriceFor(tick);
            double cost = import * price - export * price * _feedInPriceFactor;

            if (!_accounts.TryGetValue(prosumer, out var account))
                _accounts[prosumer] = account = new Account();
            account.Import += import;
            account.Export += export;
            account.Bill += cost;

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
                    $"Tick {tick} ({Utils.SlotTime(tick)}): price {price}, import {totals.Import:F3} kWh, export {totals.Export:F3} kWh");
            }
        }

        /// <summary>Market price for the tick's time slot, read once per slot. Missing row: last known price, else 0.</summary>
        private double PriceFor(int tick)
        {
            string slot = Utils.SlotTime(tick);
            if (_priceBySlot.TryGetValue(slot, out double cached))
                return cached;

            // Known limitation: a blocking database read inside the turn (see docs/simulation).
            var row = DatabaseConnection.Instance.GetEnergyMarketPricesbyTime(slot).GetAwaiter().GetResult().FirstOrDefault();
            double price = row?.Price ?? _priceBySlot.Values.LastOrDefault();
            if (row == null)
                Serilog.Log.Warning("{Agent}: no market price at {Slot}; using {Price}", Name, slot, price);

            _priceBySlot[slot] = price;
            return price;
        }

        /// <summary>Logs every prosumer's bill and the network totals; warns if ticks are incomplete.</summary>
        public void LogSummary(int expectedTicks)
        {
            if (_completeTicks < expectedTicks)
                Serilog.Log.Warning("Grid: only {Complete} of {Expected} ticks were fully reported", _completeTicks, expectedTicks);

            foreach (var (prosumer, account) in _accounts.OrderBy(a => a.Key, StringComparer.Ordinal))
            {
                Serilog.Log.Information(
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
