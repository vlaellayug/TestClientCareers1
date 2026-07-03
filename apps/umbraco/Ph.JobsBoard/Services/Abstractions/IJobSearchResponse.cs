using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Core;
using Ph.JobsBoard.Search;

namespace Ph.JobsBoard.Services.Abstractions
{
    public interface IJobSearchResponse<T> where T : class
    {
        /// <summary>
        /// Gets the total results count
        /// </summary>
        public long TotalCount { get; }

        /// <summary>
        /// Gets the criteria used to make the search
        /// </summary>
        public JobSearchCriteria Criteria { get; }

        /// <summary>
        /// Gets the paginated results
        /// </summary>
        public Paging<T> PagedResults { get; }

        /// <summary>
        /// Gets whether the search returned results
        /// </summary>
        public bool HasResults { get; }

        /// <summary>
        /// Gets the debug information (only populated when <see cref="JobSearchCriteria.DebugMode"/> is true)
        /// </summary>
        public IHtmlContent DebugInfo { get; }

        /// <summary>
        /// Determines whether the request can be cached
        /// </summary>
        public bool NotCacheable { get; }
    }
}
