using Ph.Azure.Search.Services;
using Ph.BasePackage.Extensions;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Extensions;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules;
using Umbraco.Cms.Core.Cache;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Used to return the jobs associated with a page that inherits from <see cref="JobCategoriesBase"/>
    /// </summary>
    public sealed class JobCategoryService
    {
        private readonly AppCaches appCaches;
        private readonly SearchStateService searchState;
        private readonly IJobSearchService<AzureJobResult> jobSearchService;
        private const int CacheDurationMinutes = 30;

        public JobCategoryService(IJobSearchService<AzureJobResult> jobSearchService, AppCaches appCaches, SearchStateService searchState)
        {
            this.jobSearchService = jobSearchService ?? throw new ArgumentNullException(nameof(jobSearchService));
            this.appCaches = appCaches ?? throw new ArgumentNullException(nameof(appCaches));
            this.searchState = searchState;
        }

        /// <summary>
        /// Gets the jobs associated with the passed in category (usually a Team or Location)
        /// </summary>
        public async Task<IJobSearchResponse<AzureJobResult>> GetJobsForCategory(JobCategoriesBase categoriesBase, bool useCache = true, CancellationToken cancellationToken = default)
        {
            // Check throttle state *before* any cache logic to prevent caching an empty/throttled response.
            if (searchState.IsThrottled)
            {
                return EmptyJobSearchResponse.Instance;
            }

            int cacheDuration = searchState.IsReduced ? 2 : CacheDurationMinutes; // reduce cache duration if in reduced index coverage mode

            IJobSearchResponse<AzureJobResult>? jobSearchResponse;

            if (useCache)
            {
                jobSearchResponse = await appCaches.RuntimeCache.GetUmbracoCacheItemAsync("Category.JobsSearchResponse." + categoriesBase.Id, RunSearch, cacheDuration);
            }
            else
            {
                jobSearchResponse = await RunSearch();
            }

            return jobSearchResponse ?? EmptyJobSearchResponse.Instance;

            // Local function to execute the search
            async Task<IJobSearchResponse<AzureJobResult>> RunSearch()
            {
                var criteria = categoriesBase.ToJobSearchCriteria();
                return await jobSearchService.SearchJobsAsync(criteria, cancellationToken: cancellationToken);
            }
        }

        /// <summary>
        /// Gets the number of jobs associated with the passed in category
        /// </summary>
        /// <remarks>
        /// This method relies on the cache managed by <see cref="GetJobsForCategory"/>.
        /// </remarks>
        public async Task<int> GetJobCount(JobCategoriesBase categoriesBase, bool useCache = true, CancellationToken cancellationToken = default)
        {
            // Call the main method, which is already cached and throttle-protected.
            var response = await GetJobsForCategory(categoriesBase, useCache, cancellationToken);

            // If throttled, 'response' will be EmptyJobSearchResponse.Instance, which !HasResults, so this check works correctly.
            if (response != null && response.HasResults)
            {
                return (int)response.TotalCount;
            }

            return 0;
        }

        /// <summary>
        /// Gets the number of jobs associated with the passed in category and formats them
        /// </summary>
        public async Task<string> GetJobCountFormatted(JobCategoriesBase categoriesBase, string formatString = "N0", bool useCache = true, CancellationToken cancellationToken = default)
        {
            var count = await GetJobCount(categoriesBase, useCache, cancellationToken);
            return count.ToString(formatString);
        }
    }
}
