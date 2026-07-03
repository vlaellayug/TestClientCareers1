using Ph.Video.Models;

namespace Ph.Video.Parsers
{
    [OrderBy(2)]
    public sealed class VidyardParser : IVideoParser
    {
        public string Name => "Vidyard";

        public bool IsParserFor(string url)
        {
            if (url.Contains("vidyard.com", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        public VideoResult? GetVideoFrom(string url, bool? privacyMode = null)
        {
            Uri uri= new(url);

            string? id = uri.Segments.LastOrDefault();

            if (!string.IsNullOrEmpty(id))
            {
                return new VideoResult(url, this.Name, id, string.Format("https://play.vidyard.com/{0}", id));
            }

            return null;
        }
    }
}