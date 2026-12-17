using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.DatabaseConnections;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    /// <summary>Reports the prosumer's PV generation for each tick (table Generation, kWh).</summary>
    internal sealed class ProsumerGeneratorAgent : ProsumerReadingAgent
    {
        public ProsumerGeneratorAgent(string prosumerName) : base(prosumerName) { }

        protected override string ReadingType => MessageTypes.Readings.Generation;

        protected override double? Read(int period) => DatabaseConnection.Instance.GetGenerationKWh(ProsumerId, period);
    }
}
