using Ph.Video.Models;
using System.Text.RegularExpressions;

namespace Ph.Video.Parsers
{
    /// <summary>
    /// Parses video links from Brightcove
    /// </summary>
    [OrderBy(3)]
    public sealed partial class BrightcoveParser : IVideoParser
    {
        private static readonly Regex regexMain = BrightcoveRegex();

        public string Name => "Brightcove";

        public bool IsParserFor(string url)
        {
            if (url.Contains("players.brightcove"))
            {
                return true;
            }

            return false;
        }

        public VideoResult? GetVideoFrom(string url, bool? privacyMode = null)
        {
            var match = regexMain.Match(url);

            if (match.Success && match.Groups.Count > 0)
            {
                string id = match.Groups[match.Groups.Count - 1].Value;
                return new VideoResult(url, this.Name, id, url);
            }

            return null;
        }

        [GeneratedRegex(@"players.brightcove.+\w/.+?videoId=(\w+)$", RegexOptions.IgnoreCase)]
        private static partial Regex BrightcoveRegex();
    }
}