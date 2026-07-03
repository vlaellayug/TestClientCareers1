namespace Ph.JobsBoard.Search
{
    /// <summary>
    /// Contains Umbraco aliases for job board related document types and properties
    /// </summary>
    public static class JobAliases
    {
        /// <summary>
        /// Job Board Aliases
        /// </summary>
        public static class JobBoard
        {
            /// <summary>
            /// Job Board document type alias
            /// </summary>
            public const string DocTypeAlias = "jobBoard";

            /// <summary>
            /// Get the Umbraco Node Id of the default Job Board
            /// </summary>
            public const int Id = 1231;

            /// <summary>
            /// Closed Message alias
            /// </summary>
            public const string ClosedMessage = "closedMessage";
        }

        /// <summary>
        /// Jobs RSS feed node
        /// </summary>
        public static class JobsRssFeed
        {
            /// <summary>
            /// Gets the alias of the RSS feed alias
            /// </summary>
            public const string DocTypeAlias = "jobsRSSFeed";
        }

        /// <summary>
        /// Represents the saved jobs page
        /// </summary>
        public static class JobSaved
        {
            /// <summary>
            /// The saved job page document type alias
            /// </summary>
            public const string DocTypeAlias = "jobSaved";
        }

        /// <summary>
        /// The job examine
        /// </summary>
        public static class JobSearcher
        {
            public const string IndexName = "JobIndex";
        }

        /// <summary>
        /// Job board cookie aliases
        /// </summary>
        public static class Cookie
        {
            /// <summary>
            /// The job search cookie name
            /// </summary>
            public const string JobSearchCookie = "JobSearchCookie";

            /// <summary>
            /// The saved search field within the job search cookie
            /// </summary>
            public const string SavedSearchField = "LastSearch";

            /// <summary>
            /// The name of the cookie where jobs are saved to
            /// </summary>
            public const string SavedJobsCookie = "SavedJobs";
        }
    }
}