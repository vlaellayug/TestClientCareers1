using Ph.ContentApi.Contracts.Attributes;

namespace Ph.ContentApi.Contracts.Models
{
    /// <summary>
    /// Represents a processed media item from MediaWithCrops
    /// </summary>
    [SwaggerSchema]
    public class MediaItem
    {
        /// <summary>
        /// Gets or sets the unique identifier of the media item
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the media item
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the URL of the media item
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the media type alias (e.g., "Image", "File")
        /// </summary>
        public string? MediaType { get; set; }

        /// <summary>
        /// Gets or sets the alt text for the media item (if applicable)
        /// </summary>
        public string? AltText { get; set; }

        /// <summary>
        /// Gets or sets the width of the media item (for images)
        /// </summary>
        public int? Width { get; set; }

        /// <summary>
        /// Gets or sets the height of the media item (for images)
        /// </summary>
        public int? Height { get; set; }

        /// <summary>
        /// Gets or sets the available crops for this media item
        /// </summary>
        public List<CropInfo> Crops { get; set; } = [];
    }
}