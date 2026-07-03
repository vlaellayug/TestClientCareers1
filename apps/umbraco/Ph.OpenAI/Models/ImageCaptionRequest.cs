namespace Ph.OpenAI.Models
{
    /// <summary>
    /// Represents a request to generate alt-text style image captions.
    /// </summary>
    public sealed class ImageCaptionRequest
    {
        /// <summary>
        /// Gets or sets the image URL.
        /// </summary>
        public required Uri ImageUrl { get; set; }

        /// <summary>
        /// Gets or sets the model to use.
        /// </summary>
        public string Model { get; set; } = "gpt-4o-mini";

        /// <summary>
        /// Gets or sets the requested image detail level.
        /// </summary>
        public string DetailLevel { get; set; } = "low";

        /// <summary>
        /// Gets or sets the maximum number of output tokens.
        /// </summary>
        public int MaxOutputTokens { get; set; } = 48;

        /// <summary>
        /// Gets or sets an optional prompt override.
        /// </summary>
        public string? Prompt { get; set; }

        /// <summary>
        /// Gets or sets the temperature.
        /// </summary>
        public float Temperature { get; set; } = 0.2f;
    }
}
