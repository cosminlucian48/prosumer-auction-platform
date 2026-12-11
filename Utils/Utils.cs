using System;
using System.Globalization;

namespace ProsumerAuctionPlatform
{
    public static class Utils
    {
        public static readonly Guid CorrelationId = Guid.NewGuid();

        /// <summary>Length of one tick, which is one row of the 15-minute data in the database.</summary>
        public const int MinutesPerTick = 15;

        /// <summary>Ticks per simulated day (96 for 15-minute slots).</summary>
        public const int TicksPerDay = 24 * 60 / MinutesPerTick;

        /// <summary>
        /// The database time key for a tick, e.g. tick 1 → "12:15:00 AM". The data covers one day,
        /// so tick 96 maps back to "12:00:00 AM".
        /// </summary>
        public static string SlotTime(int tick) =>
            DateTime.MinValue.AddMinutes((tick % TicksPerDay) * MinutesPerTick)
                .ToString("hh:mm:ss tt", CultureInfo.InvariantCulture);

        /// <summary>Formats a number for a message, independent of the machine's culture.</summary>
        public static string Num(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        /// <summary>Splits <c>"action p1 p2..."</c> into the action and the parameter string.</summary>
        public static bool TryParseMessage(string? content, out string action, out string parameters)
        {
            action = string.Empty;
            parameters = string.Empty;

            if (string.IsNullOrWhiteSpace(content))
                return false;

            string[] parts = content.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            action = parts[0];
            parameters = parts.Length > 1 ? parts[1].Trim() : string.Empty;
            return true;
        }

        /// <summary>
        /// Parses parameters of the form <c>"tick v1 v2..."</c>, requiring exactly
        /// <paramref name="valueCount"/> numbers after the tick.
        /// </summary>
        public static bool TryParseTickValues(string parameters, int valueCount, out int tick, out double[] values)
        {
            values = new double[valueCount];
            string[] parts = parameters.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length != valueCount + 1 ||
                !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out tick))
            {
                tick = 0;
                return false;
            }

            for (int i = 0; i < valueCount; i++)
            {
                if (!double.TryParse(parts[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]))
                    return false;
            }

            return true;
        }
    }
}
