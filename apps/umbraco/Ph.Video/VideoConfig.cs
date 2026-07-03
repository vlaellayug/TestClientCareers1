namespace Ph.Video
{
    /// <summary>
    /// Configuration for the video services
    /// </summary>
    public sealed class VideoConfig
    {
        public const string ConfigSectionName = "Video";

        /// <summary>
        /// Gets whether to enable privacy model for the service (if supported)
        /// </summary>
        public bool PrivacyMode { get; set; }
    }
}
