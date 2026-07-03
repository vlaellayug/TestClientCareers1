namespace Ph.Examine.Searcher
{
    /// <summary>
    /// The type of index to search
    /// </summary>
    public enum IndexType
    {
        /// <summary>
        /// Both content and media
        /// </summary>
        All,

        /// <summary>
        /// Just content (pages)
        /// </summary>
        Content,

        /// <summary>
        /// Just media (files)
        /// </summary>
        Media
    }
}