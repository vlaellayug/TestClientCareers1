using Ph.Video.Models;
using System.Text.RegularExpressions;

namespace Ph.Video.Parsers
{
    /// <summary>
    /// Parses video links from YouTube
    /// </summary>
    [OrderBy(0)]
    public sealed partial class YouTubeParser : IVideoParser
    {
        private static readonly Regex regex = YouTubeRegex();

        public string Name => "YouTube";

        public bool IsParserFor(string url)
        {
            if (url.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) 
                || url.Contains("youtu.be", StringComparison.OrdinalIgnoreCase) 
                || url.Contains("youtube-nocookie.com", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        public VideoResult? GetVideoFrom(string url, bool? privacyMode = null)
        {
            var match = regex.Match(url);

            if (match.Success && match.Groups.Count > 0)
            {
                string id = match.Groups[^1].Value;

                string domain = (privacyMode.HasValue && privacyMode.Value) ? "https://www.youtube-nocookie.com" : "https://www.youtube.com";

                return new VideoResult(url, this.Name, id, $"{domain}/embed/{id}?modestbranding=1&rel=0");
            }

            return null;
        }

        [GeneratedRegex(@"youtu(?:\.be|be\.com|be-nocookie\.com)/(?:.*v(?:/|=)|(?:.*/)?)([a-zA-Z0-9-_]{11,})", RegexOptions.IgnoreCase)]
        private static partial Regex YouTubeRegex();
    }
}