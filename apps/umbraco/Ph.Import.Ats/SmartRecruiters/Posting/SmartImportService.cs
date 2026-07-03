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

namespace Ph.Import.Ats.SmartRecruiters.Posting
{
    /// <summary>
    /// Service for importing jobs from SmartRecruiters using the Public Posting Service
    /// A lot the work is done in the base service
    /// </summary>
    /// <remarks>
    /// You can hook into events to perform more work if needed
    /// </remarks>
    public sealed class SmartImportService<N> : AzureImportService<N> where N : class, INewContent
    {
        public SmartImportService(IContentManagementService<AzureJob, N> managementService, ILogger<SmartImportService<N>> logger, ISiteMapXmlService<AzureJob> siteMapXmlService, ILookupGenerationService<AzureJob> lookupGenerationService,
            IDataRespositoryService<AzureJob> azureDataService, IOptions<ImportConfig> importConfig, IImportHubClientService hubClientService, IMailService mailService, AppCaches appCaches, IWebHostEnvironment webHostEnvironment,
            IOptionsMonitor<HostingSettings> hostingSettings, IEmailBuilder emailBuilder, ICacheManagementService<AzureJob> cacheManagementService, IImportLogService importLogService, IEventLookupGenerationService eventLookupGenerationService)
            : base(managementService, logger, siteMapXmlService, lookupGenerationService, azureDataService, importConfig, hubClientService, mailService, appCaches, webHostEnvironment, hostingSettings, emailBuilder, cacheManagementService, importLogService, eventLookupGenerationService)
        {
        }
    }
}
