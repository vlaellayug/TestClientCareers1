namespace Ph.EasyApply.Helpers
{
    /// <summary>
    /// Language related helper methods for normalizing and processing language codes.
    /// </summary>
    public static class LanguageHelper
    {
        /// <summary>
        /// Normalizes a given language code string to a consistent format (e.g., "en-US").
        /// It handles null, empty, or whitespace inputs, splits comma-separated codes,
        /// takes the first valid code, and replaces underscores with hyphens.
        /// </summary>
        /// <param name="languageCode">The raw language code string, which may be null, empty, or contain multiple codes.</param>
        /// <returns>
        /// A normalized language code string (e.g., "en-US"), or <see langword="null"/> if the input
        /// was null, empty, whitespace, or contained no valid codes after splitting.
        /// </returns>
        public static string? NormalizeLanguageCode(string? languageCode)
        {
            // If the input language code is null, empty, or consists only of whitespace, return null.
            // This simplifies downstream logic by ensuring a consistent 'no language specified' state.
            if (string.IsNullOrWhiteSpace(languageCode))
            {
                return null;
            }

            // Split the language code by commas, removing empty entries and trimming whitespace from each part.
            // This handles cases where multiple language preferences might be provided (e.g., "en-US,en;q=0.9").
            // We then take the first available language code as the primary preference.
            var firstLanguage = languageCode
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault();

            // If after splitting and trimming, the first language code is still null, empty, or whitespace, return null.
            // Otherwise, replace any underscores with hyphens to conform to standard BCP 47 language tag format (e.g., "en_US" becomes "en-US").
            return string.IsNullOrWhiteSpace(firstLanguage)
                ? null
                : firstLanguage.Replace('_', '-');
        }
    }
}
