using System.Collections.Generic;

namespace Ph.ContentApi.Contracts.Models.CultureHq
{
    /// <summary>
    /// The media associated with a CultureHQ story.
    /// </summary>
    /// <remarks>
    /// Media URLs may be time-limited signed URLs. As they are snapshotted at selection,
    /// stored URLs can expire; the v1 refresh story is to re-pick the block.
    /// </remarks>
    public sealed class Media
    {
        /// <summary>
        /// Gets or sets the media type (<c>video</c>, <c>image</c>, <c>gallery</c>, or <c>text</c>).
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the thumbnail URL, when available.
        /// </summary>
        public string? ThumbnailUrl { get; set; }

        /// <summary>
        /// Gets or sets the list thumbnail URL, when available.
        /// </summary>
        public string? ListThumbnailUrl { get; set; }

        /// <summary>
        /// Gets or sets the video URL, when available.
        /// </summary>
        public string? VideoUrl { get; set; }

        /// <summary>
        /// Gets or sets the single image URL, when available.
        /// </summary>
        public string? ImageUrl { get; set; }

        /// <summary>
        /// Gets or sets the gallery images.
        /// </summary>
        public IReadOnlyList<MediaImage> Images { get; set; } = [];

        /// <summary>
        /// Gets or sets the media duration in seconds, when available.
        /// </summary>
        public double? DurationSeconds { get; set; }

        /// <summary>
        /// Gets or sets the media width in pixels, when available.
        /// </summary>
        public int? Width { get; set; }

        /// <summary>
        /// Gets or sets the media height in pixels, when available.
        /// </summary>
        public int? Height { get; set; }
    }
}
