namespace Ph.ContentApi.Contracts.Models.CultureHq
{
    /// <summary>
    /// A single image within a CultureHQ story media gallery.
    /// </summary>
    public sealed class MediaImage
    {
        /// <summary>
        /// Gets or sets the image URL.
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the image caption, when available.
        /// </summary>
        public string? Caption { get; set; }
    }
}
