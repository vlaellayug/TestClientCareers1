using Microsoft.Extensions.Logging;
using Ph.Azure.Search.Services;
using Ph.Examine.Searcher;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Used to generate related content for 404 page with Azure Search
    /// </summary>
    /// <remarks>
    /// Most of the common heavy-lifting is performed in the base class
    /// </remarks>
    public class AzureNotFoundService : NotFoundServiceBase
    {
        private readonly IJobSearchService<AzureJobResult> jobSearchService;
        private readonly IUrlGenerator<AzureJob> jobUrlGenerator;
        private readonly ICacheManagementService<AzureJob> cacheManagementService;
        private readonly SearchStateService searchState;

        public AzureNotFoundService(IExamineSearcher examineSearcher, ILogger<AzureNotFoundService> logger, ISiteService siteService, IJobSearchService<AzureJobResult> jobSearchService, IUrlGenerator<AzureJob> jobUrlGenerator, ICacheManagementService<AzureJob> cacheManagementService, SearchStateService searchState) : base(examineSearcher, logger, siteService)
        {
            this.jobSearchService = jobSearchService;
            this.jobUrlGenerator = jobUrlGenerator;
            this.cacheManagementService = cacheManagementService;
            this.searchState = searchState;
        }

        /// <summary>
        /// If we detect a job URL then we assume content is not found and should therefore be deleted from the disk cache if present
        /// </summary>
        /// <param name="culture">The culture</param>
        /// <param name="jobUrl">The job URL</param>
        /// <returns></returns>
        protected override async Task DeleteCachedContentAtUrl(string culture, string jobUrl, CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrEmpty(jobUrl))
            {
                if (Uri.TryCreate(jobUrl, UriKind.Absolute, out Uri? jobReferrerUrl))
                {
                    var path = jobReferrerUrl.GetAbsolutePathDecoded();
                    bool isJobPath = jobUrlGenerator.IsExpectedBasePath(path, culture);

                    if (isJobPath)
                    {
                        if (jobUrlGenerator.TrytGetIdentifier(jobReferrerUrl, out string identifier))
                        {
                            await cacheManagementService.DeleteCachedContentAsync(identifier, cancellationToken);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// This performs a job search so we can show suggested jobs on the 404 page. It does nothing if throttled.
        /// </summary>
        /// <param name="searchTerm">The search term derived from the URL</param>
        /// <param name="culture">The culture</param>
        /// <returns>A list of jobs</returns>
        protected override async Task<IEnumerable<AzureJobResult>> GetJobSearchResults(string searchTerm, string culture, CancellationToken cancellationToken = default)
        {
            if (searchState.IsThrottled)
            {
                return [];
            }

            return await base.GetJobSearchResults(searchTerm, culture, cancellationToken);
        }

        protected override async Task<IJobSearchResponse<AzureJobResult>> GetSearchJobsResponseAsync(JobSearchCriteria criteria, string culture, bool useForPersonalisation = false, CancellationToken cancellationToken = default)
        {
            return await jobSearchService.SearchJobsAsync(criteria, culture, useForPersonalisation, cancellationToken: cancellationToken);
        }
    }
}
