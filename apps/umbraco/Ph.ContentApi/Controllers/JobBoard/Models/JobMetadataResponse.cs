using Ph.JobsBoard.Api.Models;

namespace Ph.ContentApi.Controllers.JobBoard.Models
{
    /// <summary>
    /// Response model for job metadata endpoint
    /// Contains all display configurations and filter metadata needed by the frontend
    /// to render job cards, job details, and filter UI across all job-related features
    /// </summary>
    public class JobMetadataResponse
    {
        /// <summary>
        /// Display configuration for job search result cards
        /// Used when rendering job listings from search results
        /// List of fields to display with their icons and formatting rules
        /// </summary>
        public List<FieldDisplayConfig> SearchResults { get; set; } = [];

        /// <summary>
        /// Display configuration for recommended job cards
        /// Used when rendering personalized job recommendations
        /// List of fields to display with their icons and formatting rules
        /// </summary>
        public List<FieldDisplayConfig> RecommendedJobs { get; set; } = [];

        /// <summary>
        /// Display configuration for saved job cards
        /// Used when rendering the user's saved/bookmarked jobs
        /// List of fields to display with their icons and formatting rules
        /// </summary>
        public List<FieldDisplayConfig> SavedJobs { get; set; } = [];

        /// <summary>
        /// Display configuration for recently viewed job cards
        /// Used when rendering the user's job viewing history
        /// List of fields to display with their icons and formatting rules
        /// </summary>
        public List<FieldDisplayConfig> RecentlyViewed { get; set; } = [];

        /// <summary>
        /// Display configuration for job detail page masthead
        /// Used when rendering the header section of individual job detail pages
        /// </summary>
        public JobDetailDisplayMetadata JobDetail { get; set; } = new();

        /// <summary>
        /// Filter metadata including all available filter values and hierarchical mappings
        /// Used to build the job search filter UI
        /// When facets are enabled, includes counts for each filter value
        /// </summary>
        public JobFiltersResponse Filters { get; set; } = new();
    }
}
