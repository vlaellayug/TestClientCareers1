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

namespace Ph.Import.Ats.Icims
{
    /// <summary>
    /// Import service for iCIMS. All work is delegated to <see cref="AzureImportService{N}"/>;
    /// override here to hook into events if iCIMS-specific behaviour is needed.
    /// </summary>
    public sealed class IcimsImportService<N> : AzureImportService<N> where N : class, INewContent
    {
        public IcimsImportService(
            IContentManagementService<AzureJob, N> managementService,
            ILogger<IcimsImportService<N>> logger,
            ISiteMapXmlService<AzureJob> siteMapXmlService,
            ILookupGenerationService<AzureJob> lookupGenerationService,
            IDataRespositoryService<AzureJob> azureDataService,
            IOptions<ImportConfig> importConfig,
            IImportHubClientService hubClientService,
            IMailService mailService,
            AppCaches appCaches,
            IWebHostEnvironment webHostEnvironment,
            IOptionsMonitor<HostingSettings> hostingSettings,
            IEmailBuilder emailBuilder,
            ICacheManagementService<AzureJob> cacheManagementService,
            IImportLogService importLogService,
            IEventLookupGenerationService eventLookupGenerationService)
            : base(managementService, logger, siteMapXmlService, lookupGenerationService, azureDataService, importConfig, hubClientService, mailService, appCaches, webHostEnvironment, hostingSettings, emailBuilder, cacheManagementService, importLogService, eventLookupGenerationService)
        {
        }
    }
}
