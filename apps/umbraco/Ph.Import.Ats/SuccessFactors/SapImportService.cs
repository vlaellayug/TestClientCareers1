using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Core;
using Ph.BasePackage.Email;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;

namespace Ph.Import.Ats.SuccessFactors
{
    /// <summary>
    /// Service for importing jobs from SuccessFactors into Azure Search
    /// A lot the work is done in the base service
    /// </summary>
    /// <remarks>
    /// You can hook into events to perform more work if needed
    /// </remarks>
    public sealed class SapImportService<N> : AzureImportService<N> where N : class, INewContent
    {
        /// <summary>
        /// Instantiate the job import service with the required helper services
        /// </summary>
        /// <param name="managementService">The job management service</param>
        /// <param name="logger">The Umbraco logger</param>
        /// <param name="siteMapXmlService">The service for generating an XML sitemap</param>
        /// <param name="lookupGenerationService">The service for generating lookups</param>
        /// <param name="azureDataService">The Azure data service</param>
        /// <param name="importConfig">The import configuration values</param>
        /// <param name="hubClientService">The "live logger" SignalR hub client</param>
        /// <param name="mailService">The mail service used to send any error messages</param>
        /// <param name="appCaches">The Umbraco caches</param>
        /// <remarks>
        /// You can hook into events that run when the import starts, finishes and if there is an error
        /// You can also override the base methods completely, if you wish
        /// </remarks>
        public SapImportService(IContentManagementService<AzureJob, N> managementService, ILogger<AzureImportService<N>> logger, ISiteMapXmlService<AzureJob> siteMapXmlService, ILookupGenerationService<AzureJob> lookupGenerationService,
            IDataRespositoryService<AzureJob> azureDataService, IOptions<ImportConfig> importConfig, IImportHubClientService hubClientService, IMailService mailService, AppCaches appCaches,
            IWebHostEnvironment webHostEnvironment, IOptionsMonitor<HostingSettings> hostingSettings, IEmailBuilder emailBuilder, ICacheManagementService<AzureJob> cacheManagementService, IImportLogService importLogService, IEventLookupGenerationService eventLookupGenerationService)
            : base(managementService, logger, siteMapXmlService, lookupGenerationService, azureDataService, importConfig, hubClientService, mailService, appCaches, webHostEnvironment, hostingSettings, emailBuilder, cacheManagementService, importLogService, eventLookupGenerationService)
        {
        }
    }
}
