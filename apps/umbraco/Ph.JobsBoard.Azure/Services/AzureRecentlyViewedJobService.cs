using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services;
using Umbraco.Cms.Core.Cache;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Service for storing recently viewed Azure jobs in Session state
    /// </summary>
    public sealed class AzureRecentlyViewedJobService : RecentlyViewedJobServiceBase
    {
        private readonly IAzureSearchService searchService;
        private readonly AppCaches appCaches;
        private readonly SearchStateService searchState;
        private readonly ILogger<AzureRecentlyViewedJobService> logger;

        /// <summary>
        /// Instantiate the service with a reference to Session
        /// </summary>
        /// <param name="sessionManager">The session state</param>
        public AzureRecentlyViewedJobService(ISessionManager sessionManager, IAzureSearchService searchService, AppCaches appCaches, SearchStateService searchState, ILogger<AzureRecentlyViewedJobService> logger, IOptions<PersonalisationConfig> config) 
            : base(sessionManager, config)
        {
            this.searchService = searchService;
            this.appCaches = appCaches;
            this.searchState = searchState;
            this.logger = logger;
        }

        /// <summary>
        /// Gets a list of recently viewed jobs asynchronously
        /// </summary>
        /// <returns>The list of jobs</returns>
        public override async Task<IEnumerable<AzureJobResult>> GetJobsAsync(CancellationToken cancellationToken = default)
        {
            if (session == null || searchState.IsReduced)
            {
                return [];
            }

            var ids = await session.GetObjectAsync(SessionKey, Enumerable.Empty<string>(), cancellationToken: cancellationToken);

            if (ids != null && ids.Any())
            {
                var cacheKey = "MultiJobs" + string.Join("||", ids.OrderBy(alpha => alpha));

                return await appCaches.RuntimeCache.GetCacheItemAsync(cacheKey, () => GetJobsReversed(), 1); // short term cache

                async Task<IEnumerable<AzureJobResult>> GetJobsReversed()
                {
                    var jobs = await searchService.GetMultipleVacanciesByIdAsync<AzureJobResult>(ids, cancellationToken: cancellationToken).ToListAsync(cancellationToken: cancellationToken);
                    return ReverseOrder(ids, jobs).ToArray();
                }
            }
            else
            {
                return [];
            }
        }
    }
}
