namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Maps existing content to new content
    /// </summary>
    public sealed class ContentMap<T, N>
        where T : class
        where N : class
    {
        /// <summary>
        /// Get the content to update
        /// </summary>
        public T ContentToUpdate { get; set; }

        /// <summary>
        /// Get the new content that will be used to update the content
        /// </summary>
        public N NewContent { get; set; }

        /// <summary>
        /// Gets whether the content requires updating. This is calculated based on whether the hash between <see cref="ContentToUpdate"/> and <see cref="NewContent"/> is the same.
        /// </summary>
        public bool RequiresUpdating { get; private set; }

        /// <summary>
        /// Used to map existing content to new content
        /// </summary>
        /// <param name="contentToUpdate">The content that will be updated (eg. in Umbraco)</param>
        /// <param name="newContent">The new content that will populate the content that is updated</param>
        /// <param name="requiresUpdating">A flag indicating whether the content requires updating. This should be set if the hashes don't match.</param>
        public ContentMap(T contentToUpdate, N newContent, bool requiresUpdating)
        {
            ContentToUpdate = contentToUpdate;
            NewContent = newContent;
            RequiresUpdating = requiresUpdating;
        }
    }
}
