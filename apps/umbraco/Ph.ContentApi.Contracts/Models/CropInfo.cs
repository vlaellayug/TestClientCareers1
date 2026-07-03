namespace Ph.ContentApi.Contracts.Models
{
    /// <summary>
    /// Represents crop information for a media item
    /// </summary>
    public class CropInfo
    {
        /// <summary>
        /// Gets or sets the crop URL
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the crop alias (e.g., "Mast", "Square")
        /// </summary>
        public string CropAlias { get; set; } = string.Empty;

        /// <summary>
        /// Gets the width
        /// </summary>
        public int Width { get; set; }

        /// <summary>
        /// Gets the height
        /// </summary>
        public int Height { get; set; }

        /// <summary>
        /// Gets or sets the device this crop targets (e.g., "All", "Desktop", "Mobile").
        /// </summary>
        public string Device { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the column-count layout this crop targets (e.g., "None", "TwoColumn", "ThreeColumn", "FourColumn").
        /// "None" means the crop is not column-count dependent.
        /// </summary>
        public string Layout { get; set; } = string.Empty;
    }
}