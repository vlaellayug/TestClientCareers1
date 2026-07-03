using Microsoft.AspNetCore.Http;

namespace Ph.Modules.Meta
{
    /// <summary>
    /// A service for generating metadata values - currently used by the SEO Content App but not used in Headless
    /// At some point this will be removed?
    /// </summary>
    /// <remarks>
    /// Avoid using this in future
    /// </remarks>
    public interface IMetaDataService
    {
        /// <summary>
        /// Get the page meta description
        /// </summary>
        string GenerateDescription(string metaDescription, string summary, string bodyText, string mastStrapline);

        /// <summary>
        /// Get the page title
        /// </summary>
        string GenerateTitle(string pageName, string title, string heading, string siteName, string mastStrapline);

        /// <summary>
        /// Get the page URL from the base URL
        /// </summary>
        /// <param name="baseUrl">The base URL</param>
        string GenerateUrl(string baseUrl);

        /// <summary>
        /// Gets the Metadata from Umbraco page content
        /// </summary>
        MetaData GetUmbracoMetaDataFor(StandardContentModelBase content, HttpRequest request, string? currentCulture, IEnumerable<string>? allowedQueryParams = null);
    }
}