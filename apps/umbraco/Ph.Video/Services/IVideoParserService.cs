using Ph.Video.Models;

namespace Ph.Video.Services
{
    /// <summary>
    /// Defines a service for parsing video information from a URL
    /// </summary>
    public interface IVideoParserService
    {
        /// <summary>
        /// Gets the details of the video from the URL
        /// </summary>
        /// <param name="url">The URL of the video</param>
        /// <returns>Either the details or null if not parseable</returns>
        VideoResult? GetVideoDetails(string url);
    }
}