using System.Text.Json.Serialization;

namespace Ph.ContentApi.Controllers.Translations
{
    /// <summary>
    /// API response containing all translation data: languages, domains, and dictionary items.
    /// </summary>
    public class TranslationApiResponse
    {
        /// <summary>
        /// Domain to language mappings with fallback settings.
        /// </summary>
        public IEnumerable<HostnameItem> Hostnames { get; set; } = [];

        /// <summary>
        /// Available language ISO codes.
        /// </summary>
        public IEnumerable<string> Languages { get; set; } = [];

        /// <summary>
        /// Dictionary items with translations organized in a hierarchy.
        /// </summary>
        public IEnumerable<TranslationApiDictionaryItem> Dictionaries { get; set; } = [];
    }

    /// <summary>
    /// Dictionary item with translations for each language and child items.
    /// Uses JsonExtensionData to add language translations as dynamic properties.
    /// </summary>
    public class TranslationApiDictionaryItem
    {
        /// <summary>
        /// Dictionary key (e.g., "site.welcome.title").
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Language translations as dynamic properties (e.g., "en-US": "Hello").
        /// </summary>
        [JsonExtensionData]
        public IDictionary<string, object>? Items { get; set; }

        /// <summary>
        /// Child dictionary items.
        /// </summary>
        public IEnumerable<TranslationApiDictionaryItem> Translations { get; set; } = [];
    }

    /// <summary>
    /// Domain to language mapping with fallback configuration.
    /// </summary>
    public class HostnameItem
    {
        /// <summary>
        /// Domain name (e.g., "www.example.com").
        /// </summary>
        public string Domain { get; set; } = string.Empty;

        /// <summary>
        /// Language ISO code (e.g., "en-US").
        /// </summary>
        public string IsoCode { get; set; } = string.Empty;

        /// <summary>
        /// True if this is the default language.
        /// </summary>
        public bool IsDefault { get; set; }

        /// <summary>
        /// Fallback language ISO code.
        /// </summary>
        public string? Fallback { get; set; }
    }
}