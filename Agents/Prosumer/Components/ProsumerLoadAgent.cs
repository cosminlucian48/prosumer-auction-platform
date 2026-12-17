using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.DatabaseConnections;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    /// <summary>Reports the prosumer's consumption for each tick (table Load, kWh).</summary>
    internal sealed class ProsumerLoadAgent : ProsumerReadingAgent
    {
        public ProsumerLoadAgent(string prosumerName) : base(prosumerName) { }

        protected override string ReadingType => MessageTypes.Readings.Load;

        protected override double? Read(int period) => DatabaseConnection.Instance.GetLoadKWh(ProsumerId, period);
    }
}
