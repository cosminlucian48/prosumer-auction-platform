using System.Linq;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.DatabaseConnections;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    /// <summary>Reports the prosumer's consumption for each tick (table ProsumerLoads).</summary>
    internal sealed class ProsumerLoadAgent : ProsumerReadingAgent
    {
        public ProsumerLoadAgent(string prosumerName) : base(prosumerName) { }

        protected override string ReadingType => MessageTypes.Readings.Load;

        protected override double? Read(string slotTime) =>
            DatabaseConnection.Instance.GetProsumerLoadByIdAsync(ProsumerId, slotTime)
                .GetAwaiter().GetResult()
                .FirstOrDefault()?.Load;
    }
}
