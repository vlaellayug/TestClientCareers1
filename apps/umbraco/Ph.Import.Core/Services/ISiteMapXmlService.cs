using Ph.BasePackage.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Defines a service that can generate an XML sitemap from content items
    /// </summary>
    public interface ISiteMapXmlService<T> where T : class
    {
        string XmlFilePath { get; set; }

        /// <summary>
        /// Generates the XML sitemap asynchronously
        /// </summary>
        /// <returns>A result</returns>
        Task<SiteMapXmlResult> GenerateSiteMapAsync(string baseUrl, IEnumerable<T>? content = null, CancellationToken cancellationToken = default);
    }
}