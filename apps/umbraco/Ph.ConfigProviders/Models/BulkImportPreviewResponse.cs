namespace Ph.ConfigProviders.Models
{
    /// <summary>
    /// Response model for a preview of a bulk settings import. Contains the flattened keys that would be created
    /// along with whether each key already exists in the target environment.
    /// </summary>
    public sealed class BulkImportPreviewResponse
    {
        /// <summary>
        /// Gets or sets whether the JSON parsed successfully.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the summary message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets whether the JSON was repaired (missing trailing braces) before parsing.
        /// </summary>
        public bool RepairedJson { get; set; }

        /// <summary>
        /// Gets or sets whether the supplied JSON was wrapped in a top-level "PhCreative" object.
        /// </summary>
        public bool WrappedInPhCreative { get; set; }

        /// <summary>
        /// Gets the preview entries.
        /// </summary>
        public List<BulkImportPreviewEntry> Entries { get; } = [];

        /// <summary>
        /// Gets any parse/validation errors.
        /// </summary>
        public List<string> Errors { get; } = [];
    }

    /// <summary>
    /// A single preview entry — the flattened key, a masked preview of the value, and whether a setting with this
    /// key already exists in the target environment.
    /// </summary>
    public sealed class BulkImportPreviewEntry
    {
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a masked preview of the value — first/last few characters, with the middle redacted.
        /// Never returns the full plaintext value to the back office grid.
        /// </summary>
        public string ValuePreview { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the original value length so editors can sanity check what they pasted.
        /// </summary>
        public int ValueLength { get; set; }

        /// <summary>
        /// Gets or sets whether a setting with this key already exists in the target environment and will be
        /// skipped on import.
        /// </summary>
        public bool AlreadyExists { get; set; }
    }
}
