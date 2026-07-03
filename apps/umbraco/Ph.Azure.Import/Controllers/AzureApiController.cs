using Azure;
using Azure.Search.Documents.Indexes.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.Azure.Import.Models;
using Ph.Azure.Search;
using Ph.Azure.Search.Services;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Azure.Import.Controllers
{
    /// <summary>
    /// Controller for Azure specific dashboard management
    /// </summary>
    [PluginController("Vacancies")]
    public sealed class AzureApiController : UmbracoAuthorizedJsonController
    {
        private readonly IIndexManagementService indexManagementService;
        private readonly IDashboardMaintenanceService dashboardMaintenanceService;
        private readonly IOptions<AzureSearchConfig> azureSearchConfig;
        private readonly IImportHubClientService hubClientService;

        public AzureApiController(IOptions<AzureSearchConfig> azureSearchConfig, IImportHubClientService hubClientService, IIndexManagementService indexManagementService, IDashboardMaintenanceService dashboardMaintenanceService)
        {
            this.azureSearchConfig = azureSearchConfig;
            this.indexManagementService = indexManagementService ?? throw new ArgumentNullException(nameof(indexManagementService));
            this.dashboardMaintenanceService = dashboardMaintenanceService;
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
        }

        /// <summary>
        /// Gets all index names
        /// </summary>
        [HttpGet]
        public async Task<IEnumerable<string>> GetIndexNames()
        {
            return await indexManagementService.GetAllIndexNames();
        }

        /// <summary>
        /// Gets details for the index
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<IndexResponse> GetIndexDetails()
        {
            var response = new IndexResponse();

            try
            {
                var result = await indexManagementService.GetIndex();
                response.Index = result.Value;
            }
            catch (RequestFailedException ex)
            {
                response.Error = ex.Message;
            }

            return response;
        }

        /// <summary>
        /// Gets stats for the current index
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/AzureApi/GetIndexStatistics
        /// </remarks>
        [HttpPost]
        public async Task<SearchIndexStatistics> GetIndexStats()
        {
            var response = await indexManagementService.GetIndexStatistics();
            return response.Value;
        }

        /// <summary>
        /// Gets stats for the current service
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/AzureApi/GetServiceStats
        /// </remarks>
        [HttpGet]
        public async Task<SearchServiceStatistics> GetServiceStats()
        {
            var response = await indexManagementService.GetServiceStats();
            return response.Value;
        }

        /// <summary>
        /// Gets the index capacity stats
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/AzureApi/GetIndexCapacity
        /// </remarks>
        [HttpGet]
        public async Task<IndexCapacityResponse> GetIndexCapacity()
        {
            var stats = await indexManagementService.GetServiceStats();

            IndexCapacityResponse response = new()
            {
                Indexes = stats.Value.Counters.IndexCounter.Usage,
                Quota = stats.Value.Counters.IndexCounter.Quota ?? 0
            };

            return response;
        }

        /// <summary>
        /// Creates or Updates the currently configured Azure Index
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/AzureApi/CreateOrUpdateIndex
        /// </remarks>
        [HttpPost]
        public async Task<SearchIndex> CreateOrUpdateIndex()
        {
            await hubClientService.SendInfoAlertAsync($"About to create or update the index {azureSearchConfig.Value.IndexName}...");
            var response = await indexManagementService.CreateOrUpdateIndexAsync(allowIndexDowntime: false, onlyIfUnchanged: false, deleteFirst: false);
            return response.Value;
        }

        /// <summary>
        /// Drops and then recreates the configured Azure Index. Also deleted the job cache. This is destructive, so be careful!
        /// </summary>
        /// <remarks>
        /// See /Umbraco/backoffice/Vacancies/AzureApi/DropIndex
        /// </remarks>
        [HttpPost]
        public async Task<SearchIndex> DropIndex()
        {
            await hubClientService.SendWarningAlertAsync($"About to drop the index {azureSearchConfig.Value.IndexName}...");
            var response = await indexManagementService.CreateOrUpdateIndexAsync(allowIndexDowntime: true, onlyIfUnchanged: false, deleteFirst: true);

            await dashboardMaintenanceService.ClearJobCache();

            return response.Value;
        }
    }
}
