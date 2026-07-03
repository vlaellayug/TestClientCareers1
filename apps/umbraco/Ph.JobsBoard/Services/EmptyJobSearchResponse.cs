using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Core;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Represents an empty search response with zero results and no criteria
    /// </summary>
    public sealed class EmptyJobSearchResponse : IJobSearchResponse<AzureJobResult>
    {
        private static readonly EmptyJobSearchResponse _instance = new();

        /// <summary>
        /// Always zero
        /// </summary>
        public long TotalCount => 0;

        /// <summary>
        /// Always empty
        /// </summary>
        public JobSearchCriteria Criteria => JobSearchCriteria.Empty;

        /// <summary>
        /// Never any results
        /// </summary>
        public Paging<AzureJobResult> PagedResults => new([], 20, 1, 0);

        public bool HasResults => false;

        /// <summary>
        /// The static instance 
        /// </summary>
        public static EmptyJobSearchResponse Instance => _instance;

        public IHtmlContent DebugInfo => new HtmlString("Empty Job Search Response");

        /// <summary>
        /// Determines whether the request can be cached
        /// </summary>
        public bool NotCacheable => true;
    };
}


