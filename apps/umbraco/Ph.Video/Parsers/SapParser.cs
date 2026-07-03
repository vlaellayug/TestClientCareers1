using Ph.Video.Models;

namespace Ph.Video.Parsers
{
    /// <summary>
    /// Parses video links from SAP DAM
    /// </summary>
    [OrderBy(5)]
    public sealed class SapParser : IVideoParser
    {
        public string Name => "Sap";

        public bool IsParserFor(string url)
        {
            if (url.Contains("dam.sap.com", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        public VideoResult? GetVideoFrom(string url, bool? privacyMode = null)
        {
            Uri uri = new(url);

            string? id = uri.Segments.LastOrDefault()?.TrimEnd('/');

            if (!string.IsNullOrEmpty(id))
            {
                return new VideoResult(url, this.Name, id, url);
            }

            return null;
        }
    }
}
