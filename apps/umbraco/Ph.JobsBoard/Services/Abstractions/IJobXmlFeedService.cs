using System.Xml.Linq;
using Ph.JobsBoard.Content;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Represents a service for generating XML job feeds
    /// </summary>
    public interface IJobXmlFeedService
    {
        /// <summary>
        /// Gets an XML feed in Indeed format
        /// </summary>
        Task<XDocument> GetIndeedXmlFeedAsync(JobXmlFeed model, string? culture, CancellationToken cancellationToken = default);


        /// <summary>
        /// Gets an XML feed in LinkedIn format
        /// </summary>
        Task<XDocument> GetLinkedInXmlFeedAsync(JobXmlFeed model, string? culture, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets an XML feed in RSS 2.0 format
        /// </summary>
        Task<XDocument> GetRssFeedDocumentAsync(JobXmlFeed model, string? culture, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets an XML feed in Recruitics format with hierarchical locations, teams, and salary data.
        /// </summary>
        Task<XDocument> GetRecruiticsDocumentAsync(JobXmlFeed model, string? culture, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the relative path where the cached XML is stored
        /// </summary>
        string XmlCacheDirectory { get; }

        /// <summary>
        /// Writes the passed XML to a file with the given name in the XML cache directory
        /// </summary>
        /// <param name="fileName">The name of the file to write</param>
        /// <param name="xml">The XML to write</param>
        Task WriteXmlFileToCacheAsync(string fileName, string xml, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes the XML cache directory if it's present
        /// </summary>
        /// <returns>True if deleted; otherwise false</returns>
        Task<bool> DeleteXmlCacheAsync(CancellationToken cancellationToken = default);
    }
}