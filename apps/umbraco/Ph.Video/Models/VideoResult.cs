namespace Ph.Video.Models
{
    /// <summary>
    /// Represents the output from a video URL
    /// </summary>
    public sealed class VideoResult
    {
        public VideoResult(string inputUrl, string parser, string videoId, string embedUrl)
        {
            this.InputUrl = inputUrl;
            this.EmbedUrl = embedUrl;
            this.Parser = parser;
            this.VideoId = videoId;
        }

        /// <summary>
        /// Gets the video parser name
        /// </summary>
        public string Parser { get; set; }

        /// <summary>
        /// Gets the original URL
        /// </summary>
        public string InputUrl { get; set; }

        /// <summary>
        /// Gets the video unique identifier
        /// </summary>
        public string VideoId { get; set; }

        /// <summary>
        /// Gets the URL used to embed a video (typically in an iFrame)
        /// </summary>
        public string EmbedUrl { get; set; }

        public override string ToString() => this.EmbedUrl;
    }
}
