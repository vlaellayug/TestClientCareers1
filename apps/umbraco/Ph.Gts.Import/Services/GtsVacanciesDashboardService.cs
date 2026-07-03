using System.Text.Json;
using Google.Api.Gax.Grpc;
using Google.Cloud.Talent.V4;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Services;
using Ph.Gts.Api;
using Ph.Gts.Api.Models;
using Ph.Gts.Api.Services;
using Ph.Gts.Import.Extensions;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// This powers the Vacancies dashboard within Umbraco and retrieves the jobs from GTS
    /// </summary>
    public sealed class GtsVacanciesDashboardService : DashboardContentServiceBase
    {
        private readonly GtsJobService gtsJobService;
        private readonly GtsSearchService gtsSearchService;
        private readonly IOptions<GtsConfig> config;
        private readonly ICacheManagementService<Job> cacheManagementService;

        public GtsVacanciesDashboardService(IJobJsonService atsJobJsonService, GtsJobService gtsJobService, GtsSearchService gtsSearchService, IOptions<GtsConfig> config, ICacheManagementService<Job> cacheManagementService, IIntegrationInfoService integrationInfoService, IApplicationsService applicationsDataService, ICandidateDataService candidateDataService) 
            : base(atsJobJsonService, integrationInfoService, applicationsDataService, candidateDataService)
        {
            this.gtsJobService = gtsJobService;
            this.gtsSearchService = gtsSearchService;
            this.config = config;
            this.cacheManagementService = cacheManagementService;
        }

        public override async Task<string> GetJobJsonById(string id, CancellationToken cancellationToken = default)
        {
            var job = await gtsJobService.GetJobAsync(JobName.Parse(id), cancellationToken);

            if (job != null)
            {
                return JsonSerializer.Serialize(job);
            }

            return JsonSerializer.Serialize($"Could not retrieve GTS job {id}");
        }

        public override async Task<DashboardVacanciesResponse> GetVacancies(int page = 1, int pageSize = 20, string search = "", CancellationToken cancellationToken = default)
        {
            if (long.TryParse(search, out long id))
            {
                var job = await gtsJobService.GetJobAsync(JobName.Parse(JobName.FormatProjectTenantJob(config.Value.ProjectId, config.Value.TenantId, id.ToString())), cancellationToken: cancellationToken);

                if (job != null)
                {
                    return new DashboardVacanciesResponse()
                    {
                        TotalCount = 1,
                        Vacancies = job.AsEnumerableOfOne().ToDashboardVacancies()
                    };
                }
            }

            var criteria = new GtsSearchCriteria()
            {
                PageNumber = page,
                PageSize = pageSize,
                SearchTerm = search,
                JobViewBreadth = JobView.Full,
                EnableBroadening = false,
                KeywordMatchMode = SearchJobsRequest.Types.KeywordMatchMode.KeywordMatchDisabled
            };

            var response = await gtsSearchService.SearchJobsAsync(criteria, disableSettingOfSession: true, cancellationToken: cancellationToken);

            if (response.HasResponse)
            {
                return new DashboardVacanciesResponse()
                {
                    Vacancies = response.SearchResponse.MatchingJobs.Select(j => j.Job).ToDashboardVacancies(),
                    TotalCount = response.SearchResponse.TotalSize
                };
            }

            return new DashboardVacanciesResponse();
        }

        public override async Task DeleteCachedJob(string id, CancellationToken cancellationToken = default)
        {
            var gtsJob = await gtsJobService.GetJobAsync(JobName.Parse(id), cancellationToken);

            if (gtsJob != null)
            {
                await cacheManagementService.DeleteCachedContentAsync(gtsJob.RequisitionId, cancellationToken);
                await cacheManagementService.DeleteCachedRelatedContentAsync(gtsJob.RequisitionId, cancellationToken: cancellationToken);
            }
        }

        public override async Task<CacheInfoResponse> GetCachedJobInfo(string id)
        {
            CacheInfoResponse response = new();

            var gtsJob = await gtsJobService.GetJobAsync(JobName.Parse(id));

            if (gtsJob != null) 
            {
                response.CachedItems.Add(GetCacheInfo("Cached Jobs", cacheManagementService.GetAbsolutePathToCachedContent(gtsJob.RequisitionId)));
                response.CachedItems.Add(GetCacheInfo("Cached Related Jobs", cacheManagementService.GetAbsolutePathToCachedRelatedContent(gtsJob.RequisitionId)));
            }

            return response;
        }
    }
}
