using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.Gts.Api.Models;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// The response from a job search request via the job search service
    /// </summary>
    public sealed class GtsJobSearchResponse : IJobSearchResponse<AzureJobResult>
    {
        internal Paging<AzureJobResult>? _pagedJobs = null;

        private readonly GtsSearchResponse searchResults;
        private readonly string? culture;

        /// <summary>
        /// Instantiate a new empty job search response from a request
        /// </summary>
        /// <param name="criteria">The search request</param>
        public GtsJobSearchResponse(JobSearchCriteria criteria, GtsSearchResponse searchResponse, string? culture = null)
        {
            Criteria = criteria ?? throw new ArgumentNullException(nameof(criteria));
            searchResults = searchResponse;
            this.culture = culture;
            this.TotalCount = searchResponse.SearchResponse?.TotalSize ?? 0;
            this.NotCacheable = searchResponse.NotCacheable;
        }

        /// <summary>
        /// Get or set the request made that relates to this response
        /// </summary>
        public JobSearchCriteria Criteria { get; private set; }

        /// <summary>
        /// Gets the paginated search results
        /// </summary>
        public Paging<AzureJobResult> PagedResults
        {
            get
            {
                _pagedJobs ??= searchResults != null && searchResults.HasResponse ? searchResults.SearchResponse.MatchingJobs.ToAzureJobResults().ToPagedList(Criteria.PageSize, Criteria.CurrentPage, TotalCount) : Paging<AzureJobResult>.Empty();

                return _pagedJobs;
            }
        }

        /// <summary>
        /// Gets debugging info if the JobSearchRequest.DebugMode == true;
        /// </summary>
        public IHtmlContent DebugInfo { get; internal set; } = HtmlString.Empty;

        /// <summary>
        /// Get whether there are any results
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(PagedResults))]
        public bool HasResults => searchResults != null && searchResults.HasResponse && searchResults.SearchResponse.TotalSize > 0;

        /// <summary>
        /// Gets the total number of jobs
        /// </summary>
        public long TotalCount { get; private set; }

        /// <summary>
        /// Determines whether the request can be cached
        /// </summary>
        public bool NotCacheable { get; private set; }

        /// <summary>
        /// Gets an empty search response
        /// </summary>
        public static readonly IJobSearchResponse<AzureJobResult> Empty = new GtsJobSearchResponse(JobSearchCriteria.Empty, new GtsSearchResponse(new Google.Cloud.Talent.V4.SearchJobsRequest()), null);
    }
}