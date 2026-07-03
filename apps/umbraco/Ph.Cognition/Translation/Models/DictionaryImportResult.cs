namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// The final summary returned after running a dictionary import
    /// </summary>
    public sealed class DictionaryImportResult
    {
        /// <summary>
        /// Whether the file was valid enough to attempt an import
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// How many items were created
        /// </summary>
        public int AddedCount { get; set; }

        /// <summary>
        /// How many parent dictionary items were auto-created
        /// </summary>
        public int ParentsCreatedCount { get; set; }

        /// <summary>
        /// How many rows were skipped (existing, non-ADD action, or incomplete)
        /// </summary>
        public int SkippedCount { get; set; }

        /// <summary>
        /// How many rows failed to import
        /// </summary>
        public int ErrorCount { get; set; }

        /// <summary>
        /// An overriding message (e.g. the reason the file is invalid)
        /// </summary>
        public string? ValidationMessage { get; set; }

        /// <summary>
        /// Per-row failures captured during the import
        /// </summary>
        public IList<DictionaryImportError> Errors { get; } = new List<DictionaryImportError>();

        /// <summary>
        /// A summary message
        /// </summary>
        public string Message => IsValid
            ? $"Added {AddedCount} item(s) ({ParentsCreatedCount} parent(s) created), skipped {SkippedCount}, with {ErrorCount} error(s)"
            : ValidationMessage ?? "The file could not be read.";
    }

    /// <summary>
    /// A single import failure
    /// </summary>
    public sealed class DictionaryImportError
    {
        /// <summary>
        /// The 1-based source line number of the failing row
        /// </summary>
        public int SourceLine { get; set; }

        /// <summary>
        /// The item name that failed, where known
        /// </summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>
        /// The failure message
        /// </summary>
        public string Message { get; set; } = string.Empty;
    }
}
