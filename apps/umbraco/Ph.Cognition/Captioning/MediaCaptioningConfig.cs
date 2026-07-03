namespace Ph.Cognition.Captioning
{
    /// <summary>
    /// Gets configuration for AI-generated media captions.
    /// </summary>
    public sealed class MediaCaptioningConfig
    {
        public const string ConfigSectionName = "MediaCaptioning";

        /// <summary>
        /// Gets or sets the model used to caption images.
        /// </summary>
        public string Model { get; set; } = "gpt-4o-mini";

        /// <summary>
        /// Gets or sets the image detail level. Supported values are low, high, and auto.
        /// </summary>
        public string DetailLevel { get; set; } = "low";

        /// <summary>
        /// Gets or sets the maximum output tokens.
        /// </summary>
        public int MaxOutputTokens { get; set; } = 48;

        /// <summary>
        /// Gets or sets the timeout in seconds for a single caption request.
        /// </summary>
        public int TimeoutSeconds { get; set; } = 60;

        /// <summary>
        /// Gets or sets the maximum requests per minute for batch processing.
        /// </summary>
        public int RequestsPerMinute { get; set; } = 20;

        /// <summary>
        /// Gets or sets an optional prompt override.
        /// </summary>
        public string? Prompt { get; set; }
    }
}
