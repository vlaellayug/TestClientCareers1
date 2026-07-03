using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.Gts.Api.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services;
using Umbraco.Cms.Core.Cache;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Service for storing recently viewed GTS jobs in Session state
    /// </summary>
    public sealed class GtsRecentlyViewedJobService : RecentlyViewedJobServiceBase
    {
        private readonly GtsSearchService searchService;
        private readonly AppCaches appCaches;

        /// <summary>
        /// Instantiate the service with a reference to Session
        /// </summary>
        /// <param name="sessionManager">The session state</param>
        /// <param name="searchService">The GTS search service</param>
        public GtsRecentlyViewedJobService(ISessionManager sessionManager, GtsSearchService searchService, AppCaches appCaches, IOptions<PersonalisationConfig> config) : base(sessionManager, config)
        {
            this.searchService = searchService ?? throw new ArgumentNullException(nameof(searchService));
            this.appCaches = appCaches;
        }

        /// <summary>
        /// Gets a list of recently viewed jobs asynchronously
        /// </summary>
        /// <returns>The list of jobs</returns>
        public override async Task<IEnumerable<AzureJobResult>> GetJobsAsync(CancellationToken cancellationToken = default)
        {
            if (session == null)
            {
                return [];
            }

            var ids = await session.GetObjectAsync(SessionKey, Enumerable.Empty<string>(), cancellationToken: cancellationToken);

            if (ids != null && ids.Any())
            {
                string cacheKey = "GtsRecentlyViewed" + string.Join(",", ids.OrderBy(x => x));
                return await appCaches.RuntimeCache.GetCacheItemAsync(cacheKey, () => GetMultipleJobs(ids), 1);
            }
            else
            {
                return [];
            }

            async Task<IEnumerable<AzureJobResult>> GetMultipleJobs(IEnumerable<string> ids)
            {
                return (await searchService.GetMultipleJobsByReferenceAsync(ids, ct: cancellationToken)).ToAzureJobResults().ToList();
            }
        }
    }
}
