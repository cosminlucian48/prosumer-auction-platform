using System.Linq;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.DatabaseConnections;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    /// <summary>Reports the prosumer's generation for each tick (table ProsumerGeneration).</summary>
    internal sealed class ProsumerGeneratorAgent : ProsumerReadingAgent
    {
        public ProsumerGeneratorAgent(string prosumerName) : base(prosumerName) { }

        protected override string ReadingType => MessageTypes.Readings.Generation;

        protected override double? Read(string slotTime) =>
            DatabaseConnection.Instance.GetProsumerGenerationByIdAsync(ProsumerId, slotTime)
                .GetAwaiter().GetResult()
                .FirstOrDefault()?.GenerationRate;
    }
}
