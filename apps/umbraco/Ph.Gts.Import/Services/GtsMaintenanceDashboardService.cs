using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Gts.Api;
using Ph.Import.Core;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// This powers the GTS maintenance dashboard in Umbraco within the Vacancies section
    /// </summary>
    public sealed class GtsMaintenanceDashboardService : DashboardMaintenanceServiceBase
    {
        private readonly IOptions<GtsConfig> gtsConfig;
        private readonly IImportHubClientService hubClientService;
        private readonly IDataRespositoryService<Job> dataRespositoryService;
        private readonly ILookupGenerationService<Job> lookupGenerationService;
        private readonly ISiteMapXmlService<Job> siteMapXmlService;
        private readonly ICacheManagementService<Job> cacheManagementService;
        private readonly Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment;

        public GtsMaintenanceDashboardService(IWebHostEnvironment webHostEnvironment, IOptions<ImportConfig> importConfig, IOptions<GtsConfig> gtsConfig, IAtsConfigService atsConfigService, IImportHubClientService hubClientService, IDataRespositoryService<Job> dataRespositoryService, ILookupGenerationService<Job> lookupGenerationService, ISiteMapXmlService<Job> siteMapXmlService, ICacheManagementService<Job> cacheManagementService, IRawAtsResponseService rawAtsResponseService, Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment, IImportCapabilitiesService? capabilitiesService = null)
            : base(webHostEnvironment, importConfig, atsConfigService, rawAtsResponseService, capabilitiesService)
        {
            this.gtsConfig = gtsConfig;
            this.hubClientService = hubClientService;
            this.dataRespositoryService = dataRespositoryService;
            this.lookupGenerationService = lookupGenerationService;
            this.siteMapXmlService = siteMapXmlService;
            this.cacheManagementService = cacheManagementService;
            this.hostingEnvironment = hostingEnvironment;
        }

        public override DashboardConfig GetImportConfig()
        {
            var config = new DashboardConfig()
            {
                SearchName = "GTS",
                AtsName = importConfig.Value.DataSourceName,
                IntroMessage = $"Configured using <strong>{importConfig.Value.DataSourceName}</strong> with tenant <strong>{gtsConfig.Value.TenantName}</strong>",
                IndexManagement = false,
                IndexName = this.gtsConfig.Value.ProjectId,
                SupportsSummarySkip = false,
            };

            config.Properties.Add("ATS Name", importConfig.Value.DataSourceName);
            config.Properties.Add("ATS URL", this.atsConfigService.EndpointUrl);
            config.Properties.Add("ATS User", this.atsConfigService.Username);
            config.Properties.Add("GTS Project ID", this.gtsConfig.Value.ProjectId);
            config.Properties.Add("GTS Tenant ID", this.gtsConfig.Value.TenantId);
            config.Properties.Add("GTS Tenant Name", this.gtsConfig.Value.TenantName.ToString());
            config.Properties.Add("GTS Company ID", this.gtsConfig.Value.DefaultCompanyId);
            config.Properties.Add("GTS Batch Size", this.gtsConfig.Value.MaxUploadBatchSize.ToString());

            return config;
        }

        public override async Task<IEnumerable<AlertModel>> RegenerateLookups(HttpRequest request, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await hubClientService.SendInfoAlertAsync("About to fetch all jobs from GTS to regenerate the lookups...", cancellationToken);

            var jobs = await dataRespositoryService.GetAllContent(cancellationToken);

            var results = new List<AlertModel>();

            await hubClientService.SendInfoAlertAsync("About to regenerate the GTS lookups...", cancellationToken);

            results.AddRange(await this.lookupGenerationService.GenerateLookupsAsync(jobs, cancellationToken));

            lookupGenerationService.ClearLookupMemoryCache();

            var result = await siteMapXmlService.GenerateSiteMapAsync(hostingEnvironment.ApplicationMainUrl.AbsoluteUri, jobs, cancellationToken);

            if (result.Success)
            {
                results.Add(new AlertModel(AlertType.Success, result.Message));
            }
            else
            {
                results.Add(new AlertModel(AlertType.Danger, result.Message));
            }

            return results;
        }

        public override async Task<IEnumerable<AlertModel>> VerifyJobCache(CancellationToken cancellationToken = default)
        {
            await hubClientService.SendInfoAlertAsync($"About to verify the job cache. This can take time, depending on how many jobs there are in GTS...", cancellationToken);

            var currentJobs = await dataRespositoryService.GetAllContentForComparison(cancellationToken);

            var responses = await cacheManagementService.VerifyCacheAsync(currentJobs, j => j.RequisitionId, cancellationToken);

            return responses;
        }
    }
}
