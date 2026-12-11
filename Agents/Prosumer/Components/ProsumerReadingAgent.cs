using System;
using ActressMas;
using ProsumerAuctionPlatform.Constants;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    /// <summary>
    /// Base for component agents that read one value per tick from the database and report it
    /// to their prosumer as <c>"{ReadingType} n kWh"</c>. A missing row is reported as 0, so the
    /// prosumer can always complete the tick.
    /// </summary>
    internal abstract class ProsumerReadingAgent : Agent
    {
        protected readonly string ProsumerName;
        protected readonly int ProsumerId;

        protected ProsumerReadingAgent(string prosumerName)
        {
            ProsumerName = prosumerName;
            if (!AgentNames.TryGetProsumerId(prosumerName, out ProsumerId))
                throw new ArgumentException($"Invalid prosumer name '{prosumerName}'.", nameof(prosumerName));
        }

        /// <summary>The message action sent to the prosumer, e.g. <see cref="MessageTypes.Readings.Load"/>.</summary>
        protected abstract string ReadingType { get; }

        /// <summary>Reads this prosumer's value for the database time key, or null if there is no row.</summary>
        protected abstract double? Read(string slotTime);

        public override void Act(Message message)
        {
            try
            {
                if (!Utils.TryParseMessage(message.Content, out var action, out var parameters) ||
                    action != MessageTypes.Tick ||
                    !Utils.TryParseTickValues(parameters, 0, out int tick, out _))
                    return;

                // Known limitation: a blocking database read inside the turn (see docs/simulation).
                string slotTime = Utils.SlotTime(tick);
                double? value = Read(slotTime);
                if (value == null)
                    Serilog.Log.Warning("{Agent}: no {Reading} row for prosumer {Id} at {Slot}; using 0", Name, ReadingType, ProsumerId, slotTime);

                Send(ProsumerName, $"{ReadingType} {tick} {Utils.Num(value ?? 0)}");
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error in {Agent} handling {Message}", Name, message.Content);
            }
        }
    }
}
