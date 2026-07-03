using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Ph.Azure.Search;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// Services for the Azure Search maintenance dashboard (in Umbraco backend)
    /// </summary>
    public sealed class AzureMaintenanceDashboardService : DashboardMaintenanceServiceBase
    {
        private readonly IOptions<AzureSearchConfig> azureConfig;
        private readonly IImportHubClientService hubClientService;
        private readonly IAzureSearchService azureSearchService;
        private readonly ILookupGenerationService<AzureJob> lookupGenerationService;
        private readonly ISiteMapXmlService<AzureJob> siteMapXmlService;
        private readonly IDataRespositoryService<AzureJob> azureDataService;
        private readonly ICacheManagementService<AzureJob> cacheManagementService;
        private readonly SearchStateService searchState;
        private readonly Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment;
        private readonly IEventLookupGenerationService eventLookupGenerationService;

        public AzureMaintenanceDashboardService(IWebHostEnvironment webHostEnvironment, IOptions<ImportConfig> importConfig, IAtsConfigService atsConfigService, IOptions<AzureSearchConfig> azureConfig, IImportHubClientService hubClientService, IAzureSearchService azureSearchService, ILookupGenerationService<AzureJob> lookupGenerationService, ISiteMapXmlService<AzureJob> siteMapXmlService, IDataRespositoryService<AzureJob> azureDataService, ICacheManagementService<AzureJob> cacheManagementService, IRawAtsResponseService rawAtsResponseService, SearchStateService searchState, Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment, IEventLookupGenerationService eventLookupGenerationService, IImportCapabilitiesService? capabilitiesService = null)
            : base(webHostEnvironment, importConfig, atsConfigService, rawAtsResponseService, capabilitiesService)
        {
            this.azureConfig = azureConfig;
            this.hubClientService = hubClientService;
            this.azureSearchService = azureSearchService;
            this.lookupGenerationService = lookupGenerationService;
            this.siteMapXmlService = siteMapXmlService;
            this.azureDataService = azureDataService;
            this.cacheManagementService = cacheManagementService;
            this.searchState = searchState;
            this.hostingEnvironment = hostingEnvironment;
            this.eventLookupGenerationService = eventLookupGenerationService;
        }

        public override DashboardConfig GetImportConfig()
        {
            var config = new DashboardConfig()
            {
                SearchName = "Azure Search",
                AtsName = importConfig.Value.DataSourceName,
                IntroMessage = $"Configured using <strong>{importConfig.Value.DataSourceName}</strong> with index <strong>{this.azureConfig.Value.IndexName}</strong> at <strong>{this.azureConfig.Value.SearchServiceEndPoint}</strong>",
                IndexManagement = true,
                IndexName = this.azureConfig.Value.IndexName,
                SupportsSummarySkip = importConfig.Value.EnableFastImport && (capabilitiesService?.SupportsSummarySkip ?? false),
            };

            config.Properties.Add("ATS Name", importConfig.Value.DataSourceName);
            config.Properties.Add("ATS URL", this.atsConfigService.EndpointUrl);
            config.Properties.Add("ATS User", this.atsConfigService.Username);
            config.Properties.Add("Search URL", this.azureConfig.Value.SearchServiceEndPoint.ToString());
            config.Properties.Add("Search Index", this.azureConfig.Value.IndexName);

            return config;
        }

        public override async Task<IEnumerable<AlertModel>> RegenerateLookups(HttpRequest request, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await hubClientService.SendInfoAlertAsync("About to fetch all jobs from Azure Index to regenerate the lookups...", cancellationToken);

            var options = new SearchOptions()
            {
                QueryType = SearchQueryType.Simple
            };

            foreach (var field in AzureJobResult.FieldNames)
            {
                options.Select.Add(field);
            }

            // Lookup regeneration needs the multilingual collection to derive per-culture filter labels.
            options.Select.Add(nameof(AzureJobResult.LocalizedFields));

            var jobs = await azureSearchService.GetAllJobsAsync<AzureJob>(options, cancellationToken: cancellationToken);

            var results = new List<AlertModel>();

            await hubClientService.SendInfoAlertAsync("About to regenerate the job lookups...", cancellationToken);

            results.AddRange(await this.lookupGenerationService.GenerateLookupsAsync(jobs, cancellationToken));

            lookupGenerationService.ClearLookupMemoryCache();

            await hubClientService.SendInfoAlertAsync("About to regenerate the event lookups (if enabled)...", cancellationToken);

            await this.eventLookupGenerationService.GenerateEventLookups(cancellationToken);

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
            await hubClientService.SendInfoAlertAsync($"About to verify the job cache. This can take time, depending on how many jobs there are in the index...", cancellationToken);

            var currentJobs = await azureDataService.GetAllContentForComparison(cancellationToken);

            var responses = await cacheManagementService.VerifyCacheAsync(currentJobs, j => j.Identifier, cancellationToken);

            return responses;
        }

        public override object? GetSearchState() => this.searchState;
    }
}
