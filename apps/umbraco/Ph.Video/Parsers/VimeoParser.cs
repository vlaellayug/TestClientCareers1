using Ph.Video.Models;
using System.Text.RegularExpressions;

namespace Ph.Video.Parsers
{
    [OrderBy(1)]
    public sealed partial class VimeoParser : IVideoParser
    {
        private static readonly Regex regex = VimeoRegex();

        public string Name => "Vimeo";

        public bool IsParserFor(string url)
        {
            if (url.Contains("vimeo", StringComparison.OrdinalIgnoreCase))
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
                string id = match.Groups[1].Value;

                var embedUrlBuilder = new UriBuilder($"https://player.vimeo.com/video/{id}")
                {
                    Port = -1 // prevents port from being added to URI
                };

                var query = System.Web.HttpUtility.ParseQueryString(string.Empty);

                if (privacyMode.HasValue && privacyMode.Value)
                {
                    query["dnt"] = "1";
                }

                // Check if a hash is present
                var hashGroup = match.Groups["hash"];
                if (hashGroup.Success && !string.IsNullOrEmpty(hashGroup.Value))
                {
                    query["h"] = hashGroup.Value;
                }

                embedUrlBuilder.Query = query.ToString();

                var embedUrl = embedUrlBuilder.ToString();


                return new VideoResult(url, this.Name, id, embedUrl);
            }

            return null;
        }

        [GeneratedRegex(@"(?:player\.)?vimeo\.com\/(?:channels\/(?:\w+\/)?|groups\/(?:[^\/]*)\/videos\/|video\/|)(\d{7,})(?:/(?<hash>[a-zA-Z0-9]+))?(?:\?.*)?$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
        private static partial Regex VimeoRegex();
    }
}
