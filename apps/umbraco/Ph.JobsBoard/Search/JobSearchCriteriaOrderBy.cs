namespace Ph.JobsBoard.Search
{
    /// <summary>
    /// Order or search results for job search
    /// </summary>
    public enum JobSearchCriteriaOrderBy
    {
        /// <summary>
        /// Order results by default order which is relevance
        /// </summary>
        Relevance = 0,

        /// <summary>
        /// Order results by display date descending (Newest)
        /// </summary>
        DisplayDate = 1,

        /// <summary>
        /// Order results alphabetically by title A-Z
        /// </summary>
        TitleAscending = 2,

        /// <summary>
        /// Order results by distance from user location (requires Lat Lng to be set)
        /// </summary>
        Distance = 4,

        /// <summary>
        /// Order results by best match to the job (Job Match feature)
        /// </summary>
        JobMatch = 5
    }
}