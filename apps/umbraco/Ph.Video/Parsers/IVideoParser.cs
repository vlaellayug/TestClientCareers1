using Ph.Video.Models;

namespace Ph.Video.Parsers
{
    /// <summary>
    /// Represents a service that can parse a video for embedding
    /// </summary>
    public interface IVideoParser
    {
        /// <summary>
        /// Gets the name of the video service
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Attempts to get the embed video URL from the original URL
        /// </summary>
        /// <param name="url">The original URL</param>
        /// <param name="privacyMode">Whether to attempt to use "privacy mode" if the provider supports it. If left null defaults to the settings in <see cref="VideoConfig"/> in appSettings.json</param>
        /// <returns></returns>
        VideoResult? GetVideoFrom(string url, bool? privacyMode = null);

        /// <summary>
        /// Determins if this is a parser for the given URL
        /// </summary>
        /// <param name="url">The URL to check</param>
        /// <returns>True if this can parse the URL; otherwise false</returns>
        bool IsParserFor(string url);
    }
}