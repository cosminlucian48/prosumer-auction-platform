using ActressMas;
using ProsumerAuctionPlatform.Constants;
using System;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    /// <summary>
    /// Base class for prosumer component agents that periodically read energy data from the
    /// database and forward it to the parent prosumer agent.
    /// Handles: ComponentReady announcement, ProsumerStart / Tick routing, and the
    /// 15-tick database polling cadence with startup deduplication.
    /// Subclasses only implement <see cref="ReadAndSendUpdate"/> and <see cref="Role"/>.
    /// </summary>
    internal abstract class ProsumerReadingAgent : Agent
    {
        protected readonly string ProsumerName;
        protected readonly int ProsumerId;

        private string _currentTimestamp = "";
        private bool _hasReceivedFirstTick;
        private bool _hasSentInitialReading;

        protected ProsumerReadingAgent(string prosumerName)
        {
            ProsumerName = prosumerName;
            if (!int.TryParse(prosumerName.Remove(0, 8), out ProsumerId))
                Serilog.Log.Warning("Could not parse prosumer ID from name: {Name}", prosumerName);
        }

        /// <summary>Role label sent in the <c>component_ready</c> message (e.g. <see cref="AgentRoles.Load"/>).</summary>
        protected abstract string Role { get; }

        /// <summary>
        /// Read one data point from the database at <paramref name="timestamp"/> and send the
        /// corresponding reading message to the parent prosumer agent.
        /// </summary>
        protected abstract void ReadAndSendUpdate(string timestamp);

        public override void Setup()
        {
            MasLog.Event(this, "message", $"Hi - {GetType().Name} started!");
            Send(ProsumerName, $"{MessageTypes.Lifecycle.ComponentReady} {Role}");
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

                switch (action)
                {
                    case MessageTypes.Lifecycle.ProsumerStart:
                        HandleProsumerStart();
                        break;
                    case MessageTypes.Lifecycle.Tick:
                        HandleTick(parameters);
                        break;
                }
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error processing message in {AgentName}: {Message}", Name, message?.Content);
            }
        }

        private void HandleProsumerStart()
        {
            // If tick 0 already arrived before ProsumerStart, avoid a duplicate read.
            if (_hasReceivedFirstTick)
                return;

            ReadAndSendUpdate(_currentTimestamp);
            _hasSentInitialReading = true;
        }

        private void HandleTick(string parameters)
        {
            if (!Utils.TryParseTickMessage(parameters, out int tickIndex, out DateTime simulationTime))
            {
                Serilog.Log.Warning("Failed to parse tick parameters: {Parameters}", parameters);
                return;
            }

            _hasReceivedFirstTick = true;

            // Only query database every 15 ticks (15 minutes = database data interval).
            if (tickIndex % 15 != 0)
                return;

            // If startup already sent the first data point, skip the tick-0 duplicate.
            if (tickIndex == 0 && _hasSentInitialReading)
                return;

            _currentTimestamp = simulationTime.ToString("hh:mm:ss tt");
            ReadAndSendUpdate(_currentTimestamp);
        }
    }
}
