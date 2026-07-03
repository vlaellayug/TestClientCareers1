namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Event args for the import when there are changes
    /// </summary>
    public sealed class ContentChangedEventArgs : EventArgs
    {
        /// <summary>
        /// The update result
        /// </summary>
        public ContentUpdateResult? UpdateResult { get; set; }
    }
}
