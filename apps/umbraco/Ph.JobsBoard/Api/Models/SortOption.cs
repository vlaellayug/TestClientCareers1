namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Represents a sorting option for job search results
    /// </summary>
    public class SortOption
    {
        /// <summary>
        /// The integer value to send to the API (maps to JobSearchCriteriaOrderBy enum)
        /// 0 = Relevance/Best Match, 1 = DisplayDate/Newest, 2 = TitleAscending/A-Z, 4 = Distance, 5 = JobMatch
        /// </summary>
        public int Value { get; set; }

        /// <summary>
        /// The enum member name (e.g., "Relevance", "DisplayDate", "TitleAscending", "Distance", "JobMatch")
        /// </summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>
        /// The display label for the UI (e.g., "Best Match", "Newest", "A-Z")
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Whether this is the default sort option
        /// </summary>
        public bool IsDefault { get; set; }
    }
}
