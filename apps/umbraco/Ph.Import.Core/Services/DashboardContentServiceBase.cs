using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Service for the dashboard content (eg. Vacancies)
    /// </summary>
    public abstract class DashboardContentServiceBase : IDashboardContentService
    {
        protected readonly IJobJsonService atsJobJsonService;
        private readonly IIntegrationInfoService integrationInfoService;
        private readonly IApplicationsService applicationsDataService;
        private readonly ICandidateDataService candidateDataService;

        public DashboardContentServiceBase(IJobJsonService atsJobJsonService, IIntegrationInfoService integrationInfoService, IApplicationsService applicationsDataService, ICandidateDataService candidateDataService)
        {
            this.atsJobJsonService = atsJobJsonService;
            this.integrationInfoService = integrationInfoService;
            this.applicationsDataService = applicationsDataService;
            this.candidateDataService = candidateDataService;
        }

        public abstract Task<DashboardVacanciesResponse> GetVacancies(int page = 1, int pageSize = 50, string search = "", CancellationToken cancellationToken = default);

        public abstract Task<string> GetJobJsonById(string id, CancellationToken cancellationToken = default);

        public virtual async Task<string> GetAtsJobJsonById(string id, CancellationToken cancellationToken = default)
        {
            if (atsJobJsonService.SupportsJobJson)
            {
                return await this.atsJobJsonService.GetJobJsonAsync(id, cancellationToken);
            }
            else
            {
                return string.Empty;
            }
        }

        public virtual bool SupportsAtsJobJson() => this.atsJobJsonService.SupportsJobJson;

        public abstract Task<CacheInfoResponse> GetCachedJobInfo(string id);

        public abstract Task DeleteCachedJob(string id, CancellationToken cancellationToken = default);

        protected static CacheInfo GetCacheInfo(string name, string path)
        {
            bool exists = File.Exists(path);
            DateTime? created = exists ? File.GetLastWriteTime(path) : null;
            string? daysAgo = created.HasValue ? DateHelper.DaysAgo(created.Value) : null;

            return new CacheInfo()
            {
                ContentType = name,
                Path = path,
                FileExists = exists,
                CreateTime = created,
                DaysAgo = daysAgo
            };
        }

        public virtual bool SupportsIntegrationInformation() => this.integrationInfoService.SupportsIntegrationJson;

        public virtual async Task<string> GetIntegrationJson()
            => await this.integrationInfoService.GetIntegrationJsonAsync();

        public virtual bool SupportsApplicationsList() => this.applicationsDataService.SupportsApplicationsList;

        public virtual async Task<DataResponse<JobApplication>> GetApplications(int max, string? applicationId, string? jobId, CancellationToken cancellationToken = default)
            => await this.applicationsDataService.GetDashboardApplications(max, applicationId, jobId, cancellationToken);

        public virtual async Task<string> GetCustomFieldsJson()
            => await this.integrationInfoService.GetCustomFieldsJsonAsync();

        public bool SupportsCandidatesSearch() => this.candidateDataService.SupportsCandidatesSearch;

        public async Task<DataResponse<CandidateApplications>> GetCandidates(string? email, string? jobId)
            => await this.candidateDataService.GetCandidates(email, jobId);

        public bool SupportsAtsJobSearch() => this.atsJobJsonService.SupportsJobSearch;

        public async Task<DataResponse<AtsJob>> SearchAtsJobsAsync(string? id, string? reference, string? keyword, CancellationToken cancellationToken = default)
            => await this.atsJobJsonService.SearchJobsAsync(id, reference, keyword, cancellationToken);

        public bool SupprtsIntegrationChecks() => this.integrationInfoService.SupportsIntegrationChecks;

        public async Task<List<IntegrationCheck>> GetIntegrationChecks() => await this.integrationInfoService.GetIntegrationChecksAsync();
    }
}
