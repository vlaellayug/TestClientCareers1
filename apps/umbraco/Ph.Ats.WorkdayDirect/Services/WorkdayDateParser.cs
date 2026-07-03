using System.Globalization;
using System.Text.RegularExpressions;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Parses the partial-date-with-offset format used by Workday RaaS reports
    /// (e.g. <c>2026-02-17-08:00</c> or <c>2025-03-10+05:30</c>).
    ///
    /// The native <see cref="DateTime"/> / <see cref="DateTimeOffset"/> parsers reject this format
    /// because the offset is glued directly onto the date with no time component. We split it ourselves,
    /// anchor to midnight at the source offset, and convert to UTC so the resulting value is identical
    /// regardless of where the importer is running.
    /// </summary>
    public static partial class WorkdayDateParser
    {
        // Matches yyyy-MM-dd followed by ±HH:mm (the offset). Example: 2026-02-17-08:00 -> date=2026-02-17, offset=-08:00.
        private static readonly Regex DateWithOffsetRegex = WorkdayDateRegexParser();

        /// <summary>
        /// Attempts to parse a Workday RaaS date-with-offset string into a UTC <see cref="DateTime"/>.
        /// Returns false (and a null result) for null/empty/malformed input - never throws.
        /// </summary>
        public static bool TryParseUtc(string? value, out DateTime? utcResult)
        {
            utcResult = null;

            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            try
            {
                var match = DateWithOffsetRegex.Match(value);
                if (!match.Success)
                {
                    return false;
                }

                if (!DateTime.TryParseExact(
                    match.Groups["date"].Value,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var date))
                {
                    return false;
                }

                var sign = match.Groups["sign"].Value == "-" ? -1 : 1;
                var hours = int.Parse(match.Groups["hh"].Value, CultureInfo.InvariantCulture);
                var minutes = int.Parse(match.Groups["mm"].Value, CultureInfo.InvariantCulture);

                // TimeSpan offset can't exceed ±14 hours per the BCL contract.
                if (hours > 14 || minutes > 59)
                {
                    return false;
                }

                var offset = new TimeSpan(sign * hours, sign * minutes, 0);
                var dto = new DateTimeOffset(date.Year, date.Month, date.Day, 0, 0, 0, offset);
                utcResult = dto.UtcDateTime;
                return true;
            }
            catch
            {
                utcResult = null;
                return false;
            }
        }

        [GeneratedRegex(@"^\s*(?<date>\d{4}-\d{2}-\d{2})(?<sign>[+-])(?<hh>\d{2}):(?<mm>\d{2})\s*$", RegexOptions.CultureInvariant)]
        private static partial Regex WorkdayDateRegexParser();
    }
}
