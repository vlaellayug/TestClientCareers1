using Ph.Beamery.Api.Models.Json;

namespace Ph.Beamery.Api.Extensions
{
    /// <summary>
    /// Extension methods for converting Beamery timezone identifiers to display abbreviations.
    /// </summary>
    public static class TimezoneExtensions
    {
        /// <summary>
        /// Mapping of IANA/Beamery timezone identifiers to two-letter informal abbreviations.
        /// </summary>
        /// <remarks>
        /// These abbreviations are informal and intended for compact display purposes only.
        /// For precise timezone handling, use the full IANA identifier.
        /// </remarks>
        private static readonly Dictionary<string, string> _timezoneMapping = new()
        {
            { "US/Eastern", "ET" },
            { "America/New_York", "ET" },
            { "US/Central", "CT" },
            { "America/Chicago", "CT" },
            { "US/Mountain", "MT" },
            { "America/Denver", "MT" },
            { "US/Pacific", "PT" },
            { "America/Los_Angeles", "PT" },
            { "US/Alaska", "AK" },
            { "America/Anchorage", "AK" },
            { "Pacific/Honolulu", "HT" },
            { "US/Hawaii", "HT" },
            { "Europe/London", "UK" },
            { "Europe/Paris", "FR" },
            { "Europe/Berlin", "DE" },
            { "Europe/Moscow", "MS" },
            { "Asia/Tokyo", "JP" },
            { "Asia/Seoul", "KR" },
            { "Asia/Shanghai", "CN" },
            { "Asia/Hong_Kong", "HK" },
            { "Asia/Singapore", "SG" },
            { "Australia/Sydney", "AU" },
            { "Europe/Amsterdam", "NL" },
            { "America/Toronto", "ET" },
            { "America/Vancouver", "PT" },
            { "Asia/Kolkata", "IN" },
            { "Europe/Zurich", "CH" },
            { "America/Indianapolis", "ET" }
        };

        /// <summary>
        /// Maps a Beamery timezone to a compact two-letter abbreviation for display.
        /// </summary>
        /// <param name="timezone">The Beamery timezone object containing the identifier.</param>
        /// <returns>
        /// The two-letter abbreviation if a mapping exists (e.g., "ET" for Eastern Time);
        /// otherwise, the original timezone value or empty string if null.
        /// </returns>
        /// <example>
        /// <code>
        /// var tz = new Timezone { Value = "America/New_York" };
        /// string abbr = tz.MapToTwoLetterAbbreviation(); // Returns "ET"
        /// </code>
        /// </example>
        public static string MapToTwoLetterAbbreviation(this Timezone? timezone)
        {
            if (timezone == null)
                return "";

            if (_timezoneMapping.TryGetValue(timezone.Value ?? "", out var result))
                return result;

            // Return original value
            return timezone.Value ?? "";
        }
    }
}
