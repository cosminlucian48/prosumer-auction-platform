namespace ProsumerAuctionPlatform.Constants
{
    /// <summary>
    /// Message actions. A message is <c>"action tick value..."</c>: every message after <c>tick</c>
    /// carries the tick it belongs to. Numbers use <see cref="System.Globalization.CultureInfo.InvariantCulture"/>
    /// (see <see cref="Utils.Num"/>). The protocol is described in docs/architecture.md.
    /// </summary>
    public static class MessageTypes
    {
        /// <summary><c>tick n</c>: TickAgent → everyone, once per turn.</summary>
        public const string Tick = "tick";

        /// <summary>Readings, component agents → their prosumer.</summary>
        public static class Readings
        {
            /// <summary><c>load n kWh</c></summary>
            public const string Load = "load";

            /// <summary><c>generation n kWh</c></summary>
            public const string Generation = "generation";

            /// <summary><c>car n kWh</c>: energy the electric car takes in.</summary>
            public const string Car = "car";
        }

        /// <summary>Prosumer ↔ its battery agent.</summary>
        public static class Battery
        {
            /// <summary><c>charge n kWh</c>: store up to this much surplus.</summary>
            public const string Charge = "charge";

            /// <summary><c>charged n acceptedKWh socKWh</c>: surplus energy actually taken.</summary>
            public const string Charged = "charged";

            /// <summary><c>discharge n kWh</c>: deliver up to this much.</summary>
            public const string Discharge = "discharge";

            /// <summary><c>discharged n deliveredKWh socKWh</c>: energy actually delivered.</summary>
            public const string Discharged = "discharged";
        }

        /// <summary>Prosumer → grid.</summary>
        public static class Grid
        {
            /// <summary><c>grid_exchange n importKWh exportKWh</c>: the prosumer's settled exchange for tick n.</summary>
            public const string Exchange = "grid_exchange";
        }
    }
}
