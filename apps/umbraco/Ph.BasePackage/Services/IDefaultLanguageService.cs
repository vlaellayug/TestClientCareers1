using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Used to fetch default languages effeciently
    /// </summary>
    public interface IDefaultLanguageService
    {
        /// <summary>
        /// Gets the currently configured ISO language codes (as a case-insensitive HashSet)
        /// </summary>
        HashSet<string> GetConfiguredLanguageCodes();

        /// <summary>
        /// Gets the default language ISO code
        /// </summary>
        /// <returns>The language code eg. en_US</returns>
        string GetDefaultLanguageIsoCode();

        /// <summary>
        /// Gets a shared variation context set with the default language
        /// </summary>
        /// <returns></returns>
        VariationContext GetDefaultVariationContext();

        /// <summary>
        /// Checks if the passed culture ISO code is in the list of configured language codes
        /// </summary>
        /// <param name="culture">The culture code to check eg. en_US</param>
        /// <returns></returns>
        bool SiteHasLanguageConfigured(string? culture);

        /// <summary>
        /// Tries to set the <see cref="VariationContext"/> culture to the passed language code IF it is a configured language for the site.
        /// If it is not, it falls back to setting it using the default language culture.
        /// Correctly parses quality values (q=) in the header, if provided.
        /// </summary>
        /// <param name="acceptLanguage">The ISO culture code or accept-language header</param>
        /// <returns>The validated culture code that was set</returns>
        string SetCultureOrDefault(string? acceptLanguage);

        /// <summary>
        /// Gets the culture from the Accept-Language header value or falls back to the default language culture
        /// Correctly parses quality values (q=) in the header
        /// Validates the culture is a configured site language
        /// </summary>
        /// <param name="acceptLanguage">The passed in language string eg. en-US or en-GB,en;q=0.9,en-US;q=0.8</param>
        /// <returns>The parsed, validated culture code or default language</returns>
        string GetCultureFromHeaderOrDefault(string? acceptLanguage);

        /// <summary>
        /// Clears the internal cache
        /// </summary>
        void ClearCache();
    }
}