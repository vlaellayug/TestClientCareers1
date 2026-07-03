namespace Ph.Cognition.Translation.Models
{
    /// <summary>
    /// The outcome of a single CSV row when imported into the dictionary
    /// </summary>
    public enum DictionaryImportStatus
    {
        /// <summary>
        /// The item will be (preview) or was (run) created
        /// </summary>
        Add,

        /// <summary>
        /// An item with this key already exists and overwrite is off, so it is skipped
        /// </summary>
        SkippedExists,

        /// <summary>
        /// The row's action is not ADD, so it is ignored
        /// </summary>
        SkippedAction,

        /// <summary>
        /// The row has a valid name but no translation values, so it is skipped as incomplete
        /// </summary>
        SkippedIncomplete,

        /// <summary>
        /// The row could not be processed (e.g. missing item name)
        /// </summary>
        Error
    }
}
