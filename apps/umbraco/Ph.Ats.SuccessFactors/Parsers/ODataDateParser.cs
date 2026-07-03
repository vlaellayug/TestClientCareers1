using System.Text.RegularExpressions;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Used to parse OData date strings. These are in the format /Date(1234567890000+0530)/ or /Date(1234567890000)/.
    /// </summary>
    /// <remarks>
    /// See https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/working-with-edm-datetime-data-type?locale=en-US
    /// </remarks>
    public static partial class ODataDateParser
    {
        /// <summary>
        /// Parses an OData date string into a DateTime. The input string must be in the format /Date(1234567890000+0530)/ or /Date(1234567890000)/.
        /// </summary>
        /// <param name="input">The OData date</param>
        /// <param name="fallbackOnError">Optional date returned when the data can't be parsed</param>
        /// <returns>A date</returns>
        /// <exception cref="FormatException">If no fallback is found and the date cannot be parsed this is raised</exception>
        public static DateTime ParseODataDate(string? input, DateTime? fallbackOnError = null)
        {
            if (!TryParseODataDate(input, out var dt))
            {
                if (fallbackOnError.HasValue)
                    return fallbackOnError.Value;

                throw new FormatException($"Invalid OData date format: \"{input}\"");
            }

            return dt;
        }

        /// <summary>
        /// Tries to parse an OData date string into a DateTime. The input string must be in the format /Date(1234567890000+0530)/ or /Date(1234567890000)/.
        /// </summary>
        /// <param name="input">The OData date string</param>
        /// <param name="result">The parsed result</param>
        /// <returns>True if parsed; otherwise false</returns>
        public static bool TryParseODataDate(string? input, out DateTime result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(input))
                return false;

            // Matches: /Date(1234567890000+0530)/  or  /Date(1234567890000)/  or with negative ms
            var rx = ODataDateRegex();
            var m = rx.Match(input);
            if (!m.Success)
                return false;

            // parse milliseconds since Unix epoch
            if (!long.TryParse(m.Groups["ms"].Value, out var ms))
                return false;

            // start as UTC
            var dto = DateTimeOffset.FromUnixTimeMilliseconds(ms);

            // if there's an offset like "+0530" or "-0800"
            if (m.Groups["offset"].Success)
            {
                var off = m.Groups["offset"].Value;           // e.g. "+0530"
                var sign = off[0] == '-' ? -1 : 1;
                if (!int.TryParse(off.AsSpan(1, 2), out var hh) ||
                    !int.TryParse(off.AsSpan(3, 2), out var mm))
                    return false;
                var offset = new TimeSpan(sign * hh, sign * mm, 0);
                dto = dto.ToOffset(offset);
            }

            // here we choose to return a UTC DateTime; you could do .LocalDateTime instead
            result = dto.UtcDateTime;
            return true;
        }

        [GeneratedRegex(@"^/Date\((?<ms>-?\d+)(?<offset>[+-]\d{4})?\)/$")]
        private static partial Regex ODataDateRegex();
    }
}
