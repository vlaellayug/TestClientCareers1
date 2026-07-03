using Ph.BasePackage.Core;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// A service for generating URLs for content
    /// </summary>
    public interface IUrlGenerator<T> where T : class
    {
        /// <summary>
        /// Used to generate the URLs for the content
        /// </summary>
        /// <param name="content">The content to generate the URL for</param>
        /// <returns>An array of URLs</returns>
        IJobUrl[] GenerateUrls(T content);

        /// <summary>
        /// Gets the base URLs
        /// </summary>
        /// <returns>A list of base URLs</returns>
        /// <remarks>
        /// These are combined with the content to get the full URL
        /// </remarks>
        List<IJobUrl> GetBaseUrls();

        /// <summary>
        /// Gets the 1 based position of the ID in the URL string
        /// </summary>
        /// <remarks>
        /// If URL was /en/jobs/1234343/my-job-name then the value of this would 3
        /// </remarks>
        int IdUrlPosition { get; }

        /// <summary>
        /// Used to attempt to get the main identifier segment from the URL
        /// </summary>
        /// <param name="url">The URL to interogate</param>
        /// <param name="identifier">The identifier segment to find</param>
        /// <returns>True if found; otherwise false</returns>
        bool TrytGetIdentifier(Uri url, out string identifier);

        /// <summary>
        /// Checks whether the given path is the expected path for this URL
        /// </summary>
        /// <param name="path">The URL path</param>
        /// <param name="culture">The culture</param>
        /// <returns>True if it is; otherwise false</returns>
        bool IsExpectedBasePath(string path, string? culture);
    }
}