using Google.Cloud.Talent.V4;
using Ph.BasePackage.Core;
using static Google.Cloud.Talent.V4.SearchJobsRequest.Types;

namespace Ph.Gts.Api.Models
{
    /// <summary>
    /// Criteria passed to GTS search
    /// </summary>
    public sealed class GtsSearchCriteria
    {
        /// <summary>
        /// Gets the default search radius
        /// </summary>
        public const int DefaultSearchRadius = 40;

        /// <summary>
        /// Gets the default page size (results per page)
        /// </summary>
        public const int DefaultPageSize = 10;

        /// <summary>
        /// Get or set whether to enable broadening
        /// </summary>
        public bool EnableBroadening { get; set; }

        /// <summary>
        /// Gets or sets the keyword matching mode (default is <see cref="KeywordMatchMode.Unspecified"/>)
        /// </summary>
        public KeywordMatchMode KeywordMatchMode { get; set; } = KeywordMatchMode.Unspecified;

        /// <summary>
        /// Gets or sets the diversification level that controls whether similar jobs are returned together (default is <see cref="DiversificationLevel.Unspecified"/> )
        /// </summary>
        public DiversificationLevel DiversificationLevel { get; set; } = DiversificationLevel.Unspecified;

        /// <summary>
        /// Gets or sets the breadth of fields returned (that effects what fields are returned). By default this is the minimal view, which is OK for search results.
        /// </summary>
        public JobView JobViewBreadth { get; set; } = JobView.Minimal;

        /// <summary>
        /// Gets or sets the the mode of search
        /// </summary>
        public SearchMode SearchMode { get; set; } = SearchMode.JobSearch;

        /// <summary>
        /// Gets or sets any custom ranking information
        /// </summary>
        public CustomRankingInfo? CustomRanking { get; set; }

        /// <summary>
        /// Default if empty is order by relevance - only set this if you are sure you want to override this
        /// </summary>
        public string? OrderBy { get; set; }

        /// <summary>
        /// Gets or sets the search term
        /// </summary>
        public string? SearchTerm { get; set; }

        /// <summary>
        /// Gets whether there is a search term set
        /// </summary>
        public bool HasSearchTerm => !string.IsNullOrWhiteSpace(this.SearchTerm);

        /// <summary>
        /// Gets or sets the Reference (job req)
        /// </summary>
        public string? Reference { get; set; }

        /// <summary>
        /// Gets whether there is a job req (Reference)
        /// </summary>
        public bool HasReference => !string.IsNullOrEmpty(this.Reference);

        /// <summary>
        /// Gets or sets teams to filter search by
        /// </summary>
        public IEnumerable<string> Teams { get; set; } = [];

        /// <summary>
        /// Gets or sets companies to filter search by
        /// </summary>
        public IEnumerable<string> Companies { get; set; } = [];

        /// <summary>
        /// Gets or sets contract type to filter search by
        /// </summary>
        public IEnumerable<string> ContractTypes { get; set; } = [];

        /// <summary>
        /// Gets or sets work partterns to filter search by
        /// </summary>
        public IEnumerable<string> WorkPatterns { get; set; } = [];

        /// <summary>
        /// GTS Job categories - https://cloud.google.com/talent-solution/job-search/docs/reference/rest/v4/projects.tenants.jobs#JobCategory
        /// </summary>
        public List<JobCategory> JobCategories { get; set; } = [];

        /// <summary>
        /// Gets or sets the address (search location)
        /// </summary>
        public string? Address { get; set; }

        /// <summary>
        /// Gets or sets the location
        /// </summary>
        public ILatLng? LatLng { get; set; }

        /// <summary>
        /// Gets or sets if the job is remote
        /// </summary>
        public bool? Remote { get; set; }

        /// <summary>
        /// Gets or sets if the job is hybrid
        /// </summary>
        public bool? Hybrid { get; set; }

        /// <summary>
        /// Gets or sets the search radius
        /// </summary>
        public int? Radius { get; set; }

        /// <summary>
        /// Gets or sets the page number
        /// </summary>
        public int PageNumber { get; set; } = 1;

        /// <summary>
        /// Gets or sets the page size
        /// </summary>
        public int PageSize { get; set; } = DefaultPageSize;

        /// <summary>
        /// Timespan the job was posted
        /// </summary>
        public int? PostedDays { get; set; }
    }
}
