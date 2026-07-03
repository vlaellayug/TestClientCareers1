using Ph.Ats.SuccessFactors.Models;

namespace Ph.Ats.SuccessFactors.Helpers
{
    public static class LocaleHelper
    {
        /// <summary>
        /// Normalises the passed locale string eg. en_US or en-US and falls back to a default if null/empty
        /// </summary>
        /// <param name="locale">The locale to normalise</param>
        /// <param name="defaultLocale">
        /// The locale to fall back to when <paramref name="locale"/> is null/empty. Defaults to
        /// <see cref="DefaultValues.Locale"/> (SuccessFactors' standard en_US) so callers without a
        /// configured per-instance default keep the existing behaviour. Request-driven callers should
        /// pass the configured <c>Defaults.DefaultLocale</c> here.
        /// </param>
        /// <returns>A normalised locale</returns>
        public static string NormaliseLocale(string? locale, string? defaultLocale = null)
        {
            var fallback = string.IsNullOrEmpty(defaultLocale) ? DefaultValues.Locale : defaultLocale;
            return (string.IsNullOrEmpty(locale) ? fallback : locale).Replace('-', '_');
        }
    }
}
