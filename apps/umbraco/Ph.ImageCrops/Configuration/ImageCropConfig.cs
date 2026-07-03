using System.ComponentModel.DataAnnotations;

namespace Ph.ImageCrops.Configuration
{
    /// <summary>
    /// Configuration for automatic image crop generation
    /// </summary>
    public class ImageCropConfig
    {
        public const string ConfigSectionName = "ImageCrops";

        /// <summary>
        /// Whether image crop generation is enabled
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Image quality (0-100, default 80)
        /// </summary>
        [Range(1, 100)]
        public int Quality { get; set; } = 80;

        /// <summary>
        /// Predefined crop groups. Each group declares an alias and the list of size variants for that alias.
        /// Use <see cref="ImageCropConfigExtensions.EnumerateCrops"/> for a flat (alias, width, height) view.
        /// </summary>
        [Required]
        public required List<CropGroup> Crops { get; set; }

        /// <summary>
        /// Background processing configuration
        /// </summary>
        public ProcessingSettings Processing { get; set; } = new();
    }

    /// <summary>
    /// A crop alias and the set of width/height variants generated for it.
    /// The alias must match an entry in the Umbraco Image Cropper datatype.
    /// </summary>
    public class CropGroup
    {
        /// <summary>
        /// Crop alias (e.g., "Mast", "Portrait", "Square")
        /// </summary>
        [Required]
        public required string Alias { get; set; }

        /// <summary>
        /// Size variants for this alias.
        /// </summary>
        [Required]
        public required List<CropDimension> Sizes { get; set; }
    }

    /// <summary>
    /// A single width/height pair within a <see cref="CropGroup"/>.
    /// </summary>
    public class CropDimension
    {
        /// <summary>
        /// Target width in pixels
        /// </summary>
        [Range(1, 10000)]
        public required int Width { get; set; }

        /// <summary>
        /// Target height in pixels
        /// </summary>
        [Range(1, 10000)]
        public required int Height { get; set; }
    }

    /// <summary>
    /// Flat (alias, width, height) representation of a single configured crop.
    /// Produced by <see cref="ImageCropConfigExtensions.EnumerateCrops"/>.
    /// </summary>
    public class CropDefinition
    {
        public required string Alias { get; set; }

        public required int Width { get; set; }

        public required int Height { get; set; }
    }

    /// <summary>
    /// Background processing configuration
    /// </summary>
    public class ProcessingSettings
    {
        /// <summary>
        /// How often the background service checks for pending jobs (default: 5 seconds)
        /// </summary>
        public int PollingIntervalSeconds { get; set; } = 5;

        /// <summary>
        /// Maximum number of retries before marking as failed (default: 2)
        /// </summary>
        public int MaxRetryCount { get; set; } = 2;

        /// <summary>
        /// Maximum number of images changed in a single save that are regenerated inline
        /// (synchronously, before the save returns). When more than this many images change
        /// in one save, the whole batch is deferred to the background service instead, so bulk
        /// imports don't block the save (default: 5).
        /// </summary>
        public int MaxInlineRegenerationBatchSize { get; set; } = 5;
    }

    public static class ImageCropConfigExtensions
    {
        /// <summary>
        /// Flattens the grouped crop configuration into one <see cref="CropDefinition"/> per (alias, width, height).
        /// </summary>
        public static IEnumerable<CropDefinition> EnumerateCrops(this ImageCropConfig config)
        {
            foreach (var group in config.Crops)
            {
                foreach (var size in group.Sizes)
                {
                    yield return new CropDefinition
                    {
                        Alias = group.Alias,
                        Width = size.Width,
                        Height = size.Height
                    };
                }
            }
        }
    }
}
