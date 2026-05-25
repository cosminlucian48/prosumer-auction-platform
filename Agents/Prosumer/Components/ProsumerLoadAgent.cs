using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.DatabaseConnections;
using System;
using System.Linq;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Components
{
    internal sealed class ProsumerLoadAgent : ProsumerReadingAgent
    {
        public ProsumerLoadAgent(string prosumerName) : base(prosumerName) { }

        protected override string Role => AgentRoles.Load;

        protected override void ReadAndSendUpdate(string timestamp)
        {
            try
            {
                var results = DatabaseConnection.Instance
                    .GetProsumerLoadByIdAsync(ProsumerId, timestamp)
                    .GetAwaiter().GetResult();

                var response = results.FirstOrDefault();
                if (response == null) return;

                Send(ProsumerName, $"{MessageTypes.Readings.LoadUpdate} {response.Load}");
            }
            catch (Exception ex)
            {
                MasLog.Event(this, "error", ex.Message);
            }
        }
    }
}
