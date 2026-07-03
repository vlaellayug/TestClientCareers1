using System.Diagnostics.CodeAnalysis;
using Azure.Search.Documents.Models;
using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Facets;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// The response from a job search request via the job search service
    /// </summary>
    public sealed class AzureJobSearchResponse : IJobSearchResponse<AzureJobResult>, IJobSearchFacetsResponse
    {
        internal Paging<AzureJobResult>? _pagedJobs = null;

        private readonly SearchResults<AzureJobResult>? searchResults;

        /// <summary>
        /// Instantiate a new empty job search response from a request
        /// </summary>
        /// <param name="criteria">The search request</param>
        public AzureJobSearchResponse(JobSearchCriteria criteria, SearchResults<AzureJobResult>? results)
        {
            Criteria = criteria ?? throw new ArgumentNullException(nameof(criteria));
            searchResults = results;
            this.TotalCount = searchResults?.TotalCount ?? 0;
        }

        /// <summary>
        /// Gets the facets from Azure Search (if requested)
        /// </summary>
        public JobSearchFacets? Facets { get; internal set; }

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
                _pagedJobs ??= searchResults != null ? searchResults.GetResults().Select(x => x.Document).ToPagedList(Criteria.PageSize, Criteria.CurrentPage, TotalCount) : Paging<AzureJobResult>.Empty();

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
        public bool HasResults => searchResults != null && searchResults.TotalCount > 0;

        /// <summary>
        /// Gets the total number of jobs
        /// </summary>
        public long TotalCount { get; private set; }

        /// <summary>
        /// Determines whether the request comes from a bot
        /// </summary>
        public bool NotCacheable { get; private set; }

        /// <summary>
        /// Gets an empty search response
        /// </summary>
        public static readonly AzureJobSearchResponse Empty = new AzureJobSearchResponse(JobSearchCriteria.Empty, null);
    }
}
