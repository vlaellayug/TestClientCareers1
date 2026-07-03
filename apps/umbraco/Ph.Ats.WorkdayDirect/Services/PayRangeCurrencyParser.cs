using System.Globalization;
using System.Text.RegularExpressions;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Parses the free-text "PayRangeCurrency" string returned by the Workday Job Posting Supplementary RaaS
    /// (e.g. "€35,828 - €66,537 per year", "₹1.823.461 - ₹3.386.428 per year", "$61 736 - $114 653 per year").
    ///
    /// The locale of the original string is unknown so we treat all of <c>,</c>, <c>.</c> and whitespace as
    /// possible thousands separators. We never throw - on any failure we return false and leave the out values null.
    /// </summary>
    public static partial class PayRangeCurrencyParser
    {
        // Matches a number that may use ',' '.' or whitespace as thousands separators, with optional fractional part.
        // Examples: 35,828 / 1.823.461 / 61 736 / 85.771 (could be either 85771 or 85.77 - see ResolveNumber).
        private static readonly Regex NumberRegex = NumberPayRegEx();

        // Matches contiguous non-digit, non-whitespace characters that precede a number (the currency symbol).
        // Captures things like €, $, £, ₪, ₹, ₱, zł.
        private static readonly Regex CurrencySymbolRegex = CurrencyPayRegEx();

        /// <summary>
        /// Attempts to extract the numeric min/max values and the currency symbol from a Workday pay range string.
        /// </summary>
        /// <param name="payRangeCurrency">Raw RaaS string e.g. "€35,828 - €66,537 per year"</param>
        /// <param name="minValue">Parsed minimum, or null</param>
        /// <param name="maxValue">Parsed maximum, or null</param>
        /// <param name="currency">Detected currency symbol, or null</param>
        /// <returns>True if at least <paramref name="minValue"/> was extracted; otherwise false.</returns>
        public static bool TryParse(string? payRangeCurrency, out double? minValue, out double? maxValue, out string? currency)
        {
            minValue = null;
            maxValue = null;
            currency = null;

            if (string.IsNullOrWhiteSpace(payRangeCurrency))
            {
                return false;
            }

            try
            {
                // Currency symbol: the first non-digit/whitespace/punct token immediately preceding a digit.
                var currencyMatch = CurrencySymbolRegex.Match(payRangeCurrency);
                if (currencyMatch.Success)
                {
                    currency = currencyMatch.Groups[1].Value.Trim();
                }

                var matches = NumberRegex.Matches(payRangeCurrency);
                if (matches.Count == 0)
                {
                    return false;
                }

                if (TryResolveNumber(matches[0].Value, out var min))
                {
                    minValue = min;
                }

                if (matches.Count > 1 && TryResolveNumber(matches[1].Value, out var max))
                {
                    maxValue = max;
                }

                return minValue.HasValue;
            }
            catch
            {
                // Defensive - we never want a parse failure to break job import.
                minValue = null;
                maxValue = null;
                currency = null;
                return false;
            }
        }

        /// <summary>
        /// Resolves a single matched number string into a <see cref="double"/>, treating <c>,</c> <c>.</c> and
        /// whitespace as thousands separators. Pay ranges from Workday are always whole units so we don't
        /// attempt to interpret a trailing separator as a decimal point.
        /// </summary>
        private static bool TryResolveNumber(string raw, out double value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            // Strip any whitespace, commas, and dots - all are thousands separators in this dataset.
            var digitsOnly = new string(raw.Where(char.IsDigit).ToArray());

            if (digitsOnly.Length == 0)
            {
                return false;
            }

            return double.TryParse(digitsOnly, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        [GeneratedRegex(@"\d+(?:[\., \s]\d+)*", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
        private static partial Regex NumberPayRegEx();

        [GeneratedRegex(@"([^\d\s\.,\-]+)\s*\d", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
        private static partial Regex CurrencyPayRegEx();
    }
}
