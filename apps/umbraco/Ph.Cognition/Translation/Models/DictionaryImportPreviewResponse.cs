namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// The result of validating a dictionary import CSV without writing anything to the database
    /// </summary>
    public sealed class DictionaryImportPreviewResponse
    {
        /// <summary>
        /// Whether the file was valid enough to allow an import (header present, at least one column etc.)
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// The per-row preview outcomes
        /// </summary>
        public IList<DictionaryImportItemResult> Items { get; } = new List<DictionaryImportItemResult>();

        /// <summary>
        /// Culture codes found in the header that do not match any configured Umbraco language
        /// </summary>
        public IList<string> UnmatchedCultures { get; } = new List<string>();

        /// <summary>
        /// Culture codes from the header that matched a configured Umbraco language
        /// </summary>
        public IList<string> MatchedCultures { get; } = new List<string>();

        /// <summary>
        /// An overriding message (e.g. the reason the file is invalid)
        /// </summary>
        public string? ValidationMessage { get; set; }

        /// <summary>
        /// How many rows would be added
        /// </summary>
        public int AddCount => Items.Count(x => x.Status == DictionaryImportStatus.Add);

        /// <summary>
        /// How many rows would be skipped (existing, non-ADD action, or incomplete)
        /// </summary>
        public int SkipCount => Items.Count(x =>
            x.Status == DictionaryImportStatus.SkippedExists ||
            x.Status == DictionaryImportStatus.SkippedAction ||
            x.Status == DictionaryImportStatus.SkippedIncomplete);

        /// <summary>
        /// How many rows are in error
        /// </summary>
        public int ErrorCount => Items.Count(x => x.Status == DictionaryImportStatus.Error);

        /// <summary>
        /// A summary message
        /// </summary>
        public string Message => IsValid
            ? $"{AddCount} to add, {SkipCount} skipped, {ErrorCount} errors"
            : ValidationMessage ?? "The file could not be read.";
    }
}
