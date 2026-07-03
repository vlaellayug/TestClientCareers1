using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Ph.Azure.Import.Extensions;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Services;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// Used to retrieve content for the Vacancies dashboard in Umbraco
    /// </summary>
    public sealed class AzureVacanciesDashboardService : DashboardContentServiceBase
    {
        private readonly IAzureSearchService azureSearchService;
        private readonly ICacheManagementService<AzureJob> cacheManagementService;

        public AzureVacanciesDashboardService(IAzureSearchService azureSearchService, IJobJsonService atsJobJsonService, ICacheManagementService<AzureJob> cacheManagementService,
            IIntegrationInfoService integrationInfoService, IApplicationsService applicationsDataService, ICandidateDataService candidateDataService)
            : base(atsJobJsonService, integrationInfoService, applicationsDataService, candidateDataService)
        {
            this.azureSearchService = azureSearchService;
            this.cacheManagementService = cacheManagementService;
        }

        /// <summary>
        /// Gets the vacancies to show on the dashboard
        /// </summary>
        public override async Task<DashboardVacanciesResponse> GetVacancies(int page = 1, int pageSize = 50, string search = "", CancellationToken cancellationToken = default)
        {
            search = (search ?? string.Empty).Trim();

            if (!string.IsNullOrWhiteSpace(search) && !search.Contains(' '))
            {
                var job = await azureSearchService.GetVacancyByIdAsync<AzureJob>(search.ToLowerInvariant(), cancellationToken: cancellationToken); // check if search is a job ID

                if (job != null) // it is, then return that
                {
                    return new DashboardVacanciesResponse()
                    {
                        TotalCount = 1,
                        Vacancies = job.AsEnumerableOfOne().ToVacancies()
                    };
                }
            }

            // It's not an ID, so let's do a "normal" search...

            if (page < 1)
            {
                page = 1;
            }

            if (pageSize < 10 || pageSize > 1000)
            {
                pageSize = 50;
            }

            var response = new DashboardVacanciesResponse();

            var options = new SearchOptions()
            {
                QueryType = SearchQueryType.Simple,
                IncludeTotalCount = true,
                Size = pageSize,
                Skip = (page - 1) * pageSize
            };

            options.Select.Add(nameof(AzureJob.Id));
            options.Select.Add(nameof(AzureJob.Reference));
            options.Select.Add(nameof(AzureJob.Title));
            options.Select.Add(nameof(AzureJob.DisplayDate));
            options.Select.Add(nameof(AzureJob.UpdateDate));
            options.Select.Add(nameof(AzureJob.Teams));
            options.Select.Add(nameof(AzureJob.Locations));
            options.Select.Add(nameof(AzureJob.Urls));
            options.Select.Add(nameof(AzureJobBase.OriginalId));

            search = search.Trim();

            if (string.IsNullOrEmpty(search))
            {
                options.OrderBy.Add(nameof(AzureJob.DisplayDate) + " desc");
                options.ScoringProfile = SearchConstants.DefaultScoringProfileName;
            }

            var results = await azureSearchService.SearchAsync<AzureJobResult>(search, options, cancellationToken: cancellationToken);
            var jobs = await results.GetResultsAsync().ToArrayAsync(cancellationToken: cancellationToken);

            response.TotalCount = results.TotalCount ?? 0;
            response.Vacancies = jobs.Select(x => x.Document).ToVacancies();

            return response;
        }

        public override async Task<string> GetJobJsonById(string id, CancellationToken cancellationToken = default)
        {
            return await this.azureSearchService.GetJobJsonAsync(id, cancellationToken);
        }

        /// <summary>
        /// Gets cache info for the job
        /// </summary>
        /// <param name="id">The job ID</param>
        public override Task<CacheInfoResponse> GetCachedJobInfo(string id)
        {
            CacheInfoResponse response = new();

            response.CachedItems.Add(GetCacheInfo("Cached Jobs", cacheManagementService.GetAbsolutePathToCachedContent(id)));
            response.CachedItems.Add(GetCacheInfo("Cached Related Jobs", cacheManagementService.GetAbsolutePathToCachedRelatedContent(id)));

            foreach (var path in cacheManagementService.GetAbsolutePathsToCachedApplicationForms(id))
            {
                response.CachedItems.Add(GetCacheInfo("Cached Easy Apply Form", path));
            }

            return Task.FromResult(response);
        }

        /// <summary>
        /// Deletes the cached job
        /// </summary>
        /// <param name="id">The job ID</param>
        public override async Task DeleteCachedJob(string id, CancellationToken cancellationToken = default)
        {
            await cacheManagementService.DeleteCachedContentAsync(id, cancellationToken);
            await cacheManagementService.DeleteCachedRelatedContentAsync(id, cancellationToken: cancellationToken);
            await cacheManagementService.DeleteCachedApplicationFormsAsync(id, cancellationToken);
        }
    }
}
