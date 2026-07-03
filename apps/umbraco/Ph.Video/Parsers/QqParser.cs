using Ph.Video.Models;
using System.Text.RegularExpressions;

namespace Ph.Video.Parsers
{
    /// <summary>
    /// Parses video links from qq.com
    /// </summary>
    [OrderBy(4)]
    public sealed partial class Qq : IVideoParser
    {
        private static readonly Regex regex = QQRegex();

        public string Name => "QQ";

        public bool IsParserFor(string url)
        {
            if (url.Contains("qq.com", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        public VideoResult? GetVideoFrom(string url, bool? privacyMode = null)
        {
            var match = regex.Match(url);

            if (match.Success)
            {
                string id = match.Groups["id1"].Success ? match.Groups["id1"].Value : match.Groups["id2"].Value;

                return new VideoResult(url, this.Name, id, string.Format("https://v.qq.com/txp/iframe/player.html?vid={0}", id));
            }

            return null;
        }

        [GeneratedRegex(@"qq\.com/.*(?:page/(?<id1>[^\.]+)\.html|player\.html\?vid=(?<id2>[^\&]+))", RegexOptions.IgnoreCase)]
        private static partial Regex QQRegex();
    }
}