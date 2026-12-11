namespace ProsumerAuctionPlatform.Services
{
    /// <summary>
    /// Strongly-typed configuration for the AI policy adapter.
    /// Bound to the <c>"AiPolicy"</c> section in appsettings.
    /// The API key is intentionally excluded — supply it via user secrets or an
    /// environment variable (<c>AiPolicy__ApiKey</c>) only.
    /// </summary>
    public sealed class AiPolicyOptions
    {
        /// <summary>
        /// OpenAI-compatible chat completion endpoint.
        /// GitHub Models: <c>https://models.inference.ai.azure.com</c>
        /// OpenAI:        <c>https://api.openai.com/v1</c>
        /// </summary>
        public string Endpoint { get; set; } = "https://models.inference.ai.azure.com";

        /// <summary>Model identifier understood by the endpoint (e.g. <c>gpt-4o-mini</c>).</summary>
        public string Model { get; set; } = "gpt-4o-mini";

        /// <summary>Maximum tokens in the model response. Keep low — only JSON channel order needed.</summary>
        public int MaxTokens { get; set; } = 150;

        /// <summary>
        /// Sampling temperature. 0.0 = fully deterministic output for reproducible experiments.
        /// </summary>
        public float Temperature { get; set; } = 0.0f;

        /// <summary>
        /// API key for the chosen endpoint.
        /// Supply via user secrets (<c>AiPolicy:ApiKey</c>) or the environment variable
        /// <c>AiPolicy__ApiKey</c>. Never store in appsettings.json.
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Name of the embedded prompt file to use (without extension), from
        /// <c>Resources/Prompts/</c>. Available options: <c>conservative</c>,
        /// <c>price-aware</c>, <c>battery-protective</c>.
        /// Defaults to <c>conservative</c>.
        /// </summary>
        public string PromptName { get; set; } = "conservative";
    }
}
