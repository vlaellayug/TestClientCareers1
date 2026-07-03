namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// Represents a single parsed row from the dictionary import CSV
    /// </summary>
    public sealed class DictionaryImportRow
    {
        /// <summary>
        /// The 1-based line number of this row in the source file (including the header row)
        /// </summary>
        public int SourceLine { get; set; }

        /// <summary>
        /// The raw action value (e.g. ADD, REMOVE, REVIEW)
        /// </summary>
        public string Action { get; set; } = string.Empty;

        /// <summary>
        /// The raw camelCase parent dictionary key (e.g. applyForm). Empty for root items.
        /// </summary>
        public string ParentDictionary { get; set; } = string.Empty;

        /// <summary>
        /// The dictionary item name (key) to create
        /// </summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>
        /// The ignored 'key' column value, retained only for error reporting
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Translation values keyed by the normalised culture code (e.g. en-US) as read from the header
        /// </summary>
        public IDictionary<string, string?> Translations { get; } = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
    }
}
