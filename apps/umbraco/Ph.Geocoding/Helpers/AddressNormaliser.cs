using System.Globalization;
using System.Text;

namespace Ph.Geocoding.Helpers
{
    /// <summary>
    /// Normalises raw address strings into a stable cache key so that cosmetically-equal addresses
    /// (differing only in case, whitespace, empty components, or Unicode form) share a cache entry.
    /// </summary>
    /// <remarks>
    /// This is intended for the <em>cache key only</em> - the original (lightly cleaned) address is what
    /// gets sent to the geocoding API, since Google handles messy input well and over-scrubbing can
    /// change which place is returned. The normalisation here is deliberately conservative: it does not
    /// remove diacritics, expand abbreviations (e.g. "St" -> "Street"), or reformat postcodes.
    /// </remarks>
    public static class AddressNormaliser
    {
        /// <summary>
        /// Produces a stable cache key for the given address, or an empty string if the address has no
        /// meaningful content.
        /// </summary>
        /// <param name="address">The raw address string.</param>
        /// <returns>A normalised key, or <see cref="string.Empty"/> when the input is null/blank.</returns>
        public static string NormaliseForCacheKey(string? address)
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                return string.Empty;
            }

            // Canonical Unicode form so e.g. precomposed vs combining-diacritic forms of the same text match.
            var normalised = address.Normalize(NormalizationForm.FormC);

            // Split on commas, trim each component, drop blanks - collapses ", London, , UK" -> "london, uk".
            var components = normalised
                .Split(',')
                .Select(component => CollapseWhitespace(component))
                .Where(component => !string.IsNullOrEmpty(component));

            // Culture-invariant lowercasing so the key is stable regardless of server locale.
            return string.Join(", ", components).ToLowerInvariant();
        }

        /// <summary>
        /// Trims the value and collapses any internal runs of whitespace to a single space.
        /// </summary>
        private static string CollapseWhitespace(string value)
        {
            var builder = new StringBuilder(value.Length);
            var previousWasWhitespace = false;

            foreach (var ch in value.Trim())
            {
                if (char.IsWhiteSpace(ch))
                {
                    if (!previousWasWhitespace)
                    {
                        builder.Append(' ');
                    }

                    previousWasWhitespace = true;
                }
                else
                {
                    builder.Append(ch);
                    previousWasWhitespace = false;
                }
            }

            return builder.ToString();
        }
    }
}
