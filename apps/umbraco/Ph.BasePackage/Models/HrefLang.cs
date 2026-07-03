namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents content for Href lang tag
    /// </summary>
    /// <remarks>
    /// See https://developers.google.com/search/docs/advanced/crawling/localized-versions
    /// </remarks>
    public sealed class HrefLang
    {
        public HrefLang()
        {
            this.Url = "#";
        }

        /// <summary>
        /// Get or set the culture
        /// </summary>
        public string? Culture { get; set; }

        /// <summary>
        /// Ger or set the absolute URL of the page for this culture
        /// </summary>
        public string Url { get; set; }

        /// <summary>
        /// Get or set if this is the x-default
        /// </summary>
        public bool IsDefault { get; set; }
    }
}
