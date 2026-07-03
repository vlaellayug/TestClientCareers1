using System.Diagnostics.CodeAnalysis;
using Google.Cloud.Talent.V4;

namespace Ph.Gts.Api.Models
{
    /// <summary>
    /// Gets a wrapper response that contains both the search response and the search request
    /// </summary>
    public sealed class GtsSearchResponse
    {
        /// <summary>
        /// Instantiate the search response from the underlying values
        /// </summary>
        /// <param name="request">The job request made for this search</param>
        public GtsSearchResponse(SearchJobsRequest request)
        {
            this.SearchRequest = request;
        }

        /// <summary>
        /// Gets the request made that results in this <see cref="SearchResponse"/>
        /// </summary>
        public SearchJobsRequest SearchRequest { get; internal set; }

        /// <summary>
        /// Gets the GTS job search response, which contains the search results from the <see cref="SearchRequest"/>
        /// </summary>
        public SearchJobsResponse? SearchResponse { get; internal set; }

        /// <summary>
        /// Gets whether this contains a <see cref="SearchResponse"/>
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(SearchResponse))]
        public bool HasResponse => this.SearchResponse != null;

        /// <summary>
        /// Determines whether the request can be cached
        /// </summary>
        public bool NotCacheable { get; set; }
    }
}
