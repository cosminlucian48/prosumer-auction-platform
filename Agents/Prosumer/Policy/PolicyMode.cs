namespace ProsumerAuctionPlatform.Agents.Prosumer.Policy
{
    /// <summary>
    /// Selects the decision policy used by all prosumer agents in a simulation run.
    /// Configured via the <c>"PolicyMode"</c> key in appsettings or environment variables.
    /// </summary>
    public enum PolicyMode
    {
        /// <summary>
        /// Static rule-based policy: battery first, then grid.
        /// Zero external calls; fully reproducible. Default.
        /// </summary>
        Deterministic,

        /// <summary>
        /// Policy decisions are delegated to an LLM via an OpenAI-compatible API.
        /// Falls back to deterministic when the provider is unreachable or returns
        /// an invalid response.
        /// </summary>
        AI,
    }
}
