using ActressMas;
using ProsumerAuctionPlatform.Constants;

namespace ProsumerAuctionPlatform.Agents.Support
{
    /// <summary>
    /// The simulation clock. Broadcasts <c>tick n</c> once per turn, for <c>totalTicks</c> ticks.
    /// One tick is one 15-minute data slot (see <see cref="Utils.SlotTime"/>). Time comes only from
    /// the turn loop: no timers, so a run is repeatable.
    /// </summary>
    internal sealed class TickAgent : Agent
    {
        private readonly int _totalTicks;
        private int _nextTick;

        public TickAgent(int totalTicks)
        {
            _totalTicks = totalTicks;
        }

        // Nobody sends messages to the tick agent, so ActDefault runs every turn after Setup.
        public override void ActDefault()
        {
            if (_nextTick >= _totalTicks)
                return;

            Broadcast($"{MessageTypes.Tick} {_nextTick}");
            _nextTick++;
        }
    }
}
