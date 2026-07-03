namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// The per-row outcome of a dictionary import (used for both preview and run)
    /// </summary>
    public sealed class DictionaryImportItemResult
    {
        /// <summary>
        /// The 1-based source line number of the row this result relates to
        /// </summary>
        public int SourceLine { get; set; }

        /// <summary>
        /// The dictionary item name (key) being added, where known
        /// </summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>
        /// The expanded parent dictionary key (e.g. Apply Form), or empty for a root item
        /// </summary>
        public string ParentKey { get; set; } = string.Empty;

        /// <summary>
        /// The outcome for this row
        /// </summary>
        public DictionaryImportStatus Status { get; set; }

        /// <summary>
        /// A human-readable message explaining the outcome (especially for skips and errors)
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// The culture codes that will be (preview) or were (run) set for this item
        /// </summary>
        public IList<string> Cultures { get; } = new List<string>();
    }
}
