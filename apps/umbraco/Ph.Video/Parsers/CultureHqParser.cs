using Ph.Video.Models;

namespace Ph.Video.Parsers
{
    /// <summary>
    /// Parses video links from CultureHQ
    /// </summary>
    [OrderBy(3)]
	public sealed class CultureHqParser : IVideoParser
	{
		public string Name => "CultureHQ";

		public bool IsParserFor(string url)
		{
			if (url.Contains("culturehq.com", StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}

			return false;
		}

		public VideoResult? GetVideoFrom(string url, bool? privacyMode = null)
		{
			Uri uri = new(url);

			string? id = uri.Segments.LastOrDefault();

			if (!string.IsNullOrEmpty(id))
			{
				return new VideoResult(url, this.Name, id, string.Format("https://platform.culturehq.com/story/{0}", id));
			}

			return null;
		}
	}
}
