namespace Ph.ConfigProviders.Models
{
    /// <summary>
    /// Response model for a bulk settings import.
    /// </summary>
    public sealed class BulkImportResponse
    {
        /// <summary>
        /// Gets or sets whether the import completed without errors.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the summary message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of created settings.
        /// </summary>
        public int CreatedCount { get; set; }

        /// <summary>
        /// Gets or sets the number of skipped settings.
        /// </summary>
        public int SkippedCount { get; set; }

        /// <summary>
        /// Gets or sets whether the JSON was repaired before parsing.
        /// </summary>
        public bool RepairedJson { get; set; }

        /// <summary>
        /// Gets the created keys.
        /// </summary>
        public List<string> CreatedKeys { get; } = [];

        /// <summary>
        /// Gets the skipped keys.
        /// </summary>
        public List<string> SkippedKeys { get; } = [];

        /// <summary>
        /// Gets the validation or import errors.
        /// </summary>
        public List<string> Errors { get; } = [];
    }
}
