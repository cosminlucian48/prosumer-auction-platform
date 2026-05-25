using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.DatabaseConnections;
using System;
using System.Linq;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    internal sealed class ProsumerGeneratorAgent : ProsumerReadingAgent
    {
        public ProsumerGeneratorAgent(string prosumerName) : base(prosumerName) { }

        protected override string Role => AgentRoles.Generator;

        protected override void ReadAndSendUpdate(string timestamp)
        {
            try
            {
                var results = DatabaseConnection.Instance
                    .GetProsumerGenerationByIdAsync(ProsumerId, timestamp)
                    .GetAwaiter().GetResult();

                var response = results.FirstOrDefault();
                if (response == null) return;

                Send(ProsumerName, $"{MessageTypes.Readings.GenerationUpdate} {response.GenerationRate}");
            }
            catch (Exception ex)
            {
                MasLog.Event(this, "error", ex.Message);
            }
        }
    }
}
