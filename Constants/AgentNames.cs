namespace ProsumerAuctionPlatform.Constants
{
    /// <summary>
    /// Agent names. Agents address each other only by these names, so every name is built here.
    /// </summary>
    public static class AgentNames
    {
        public const string Grid = "grid";
        public const string Tick = "tick";

        private const string ProsumerPrefix = "prosumer";

        public static string GetProsumerName(int prosumerId) => $"{ProsumerPrefix}{prosumerId}";
        public static string GetBatteryName(string prosumerName) => $"battery{prosumerName}";
        public static string GetCarName(string prosumerName) => $"car{prosumerName}";
        public static string GetGeneratorName(string prosumerName) => $"generator{prosumerName}";
        public static string GetLoadName(string prosumerName) => $"load{prosumerName}";

        /// <summary>
        /// Reads the numeric id from a prosumer name such as "prosumer12". The id selects the
        /// prosumer's rows in the database, so names must follow this pattern.
        /// </summary>
        public static bool TryGetProsumerId(string prosumerName, out int prosumerId)
        {
            prosumerId = 0;
            return prosumerName.StartsWith(ProsumerPrefix, System.StringComparison.Ordinal)
                && int.TryParse(prosumerName.AsSpan(ProsumerPrefix.Length), out prosumerId)
                && prosumerId > 0;
        }
    }
}
