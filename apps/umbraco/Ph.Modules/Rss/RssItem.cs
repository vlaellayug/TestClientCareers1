namespace Ph.Modules.Rss
{
    /// <summary>
    /// An individual item in an RSS channel
    /// </summary>
    public sealed class RssItem
    {
        /// <summary>
        /// Get or set the item title
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Get or set the item description
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Get or set the item URL
        /// </summary>
        public string? Link { get; set; }

        /// <summary>
        /// Get or set a string that uniquely identifies this item
        /// </summary>
        public string? Guid { get; set; }

        /// <summary>
        /// Get or set the date the item was published
        /// </summary>
        public DateTime PubDate { get; set; }

        /// <summary>
        /// Get or set the encoded content (wrapped in CDATA) for the entire item
        /// </summary>
        public string ContentEncoded { get; set; } = string.Empty;
    }
}