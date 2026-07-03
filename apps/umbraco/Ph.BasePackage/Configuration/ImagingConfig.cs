using SixLabors.ImageSharp.Processing;
using System.ComponentModel.DataAnnotations;

namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Gets the default image processing values
    /// </summary>
    /// <remarks>
    /// These should be overriden in appSettings.json if you need to change them globally
    /// </remarks>
    public sealed class ImagingConfig
    {
        public const string ConfigSectionName = "Imaging";

        /// <summary>
        /// Gets the default image quality
        /// </summary>
        [Range(1, 100)]
        public int DefaultQuality { get; set; } = 75;

        /// <summary>
        /// Gets the default background colour
        /// </summary>
        public string? DefaultBgColor { get; set; } = null;

        /// <summary>
        /// Gets the default resize mode
        /// </summary>
        public ResizeMode DefaultResizeMode { get; set; } = ResizeMode.Crop;

        /// <summary>
        /// Get the property alias for the alt text for images
        /// </summary>
        public string AltTextAlias { get; set; } = "altText";

        /// <summary>
        /// Gets the override link domain (usually the UAT URL)
        /// Usage: This forces the media urls to use the configured domain link when running in Development. It is ignored in Production.
        /// </summary>
        public string? OverrideLink { get; set; }

        /// <summary>
        /// Determines if the override link will be used
        /// </summary>
        public bool EnableOverrideLink { get; set; }
    }
}
