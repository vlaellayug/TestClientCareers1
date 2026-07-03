using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Core;
using Ph.BasePackage.Email;
using Ph.BasePackage.Services;
using Ph.Gts.Import.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;

namespace Ph.Import.Ats.WorkdayGts
{
    /// <summary>
    /// Service for importing jobs from Workday
    /// A lot the work is done in the base service
    /// </summary>
    /// <remarks>
    /// You can hook into events to perform more work if needed
    /// </remarks>
    public sealed class WorkdayImportService<N> : GtsImportService<N> where N : class, INewContent
    {
        public WorkdayImportService(IContentManagementService<Job, N> managementService, ILogger<ImportServiceBase<Job, N>> logger, ISiteMapXmlService<Job> siteMapXmlService, ILookupGenerationService<Job> lookupGenerationService,
            IDataRespositoryService<Job> dataRespositoryService, IOptions<ImportConfig> importConfig, IImportHubClientService hubClientService, IMailService mailService, AppCaches appCaches, IWebHostEnvironment webHostEnvironment,
            IOptionsMonitor<HostingSettings> hostingSettings, IEmailBuilder emailBuilder, ICacheManagementService<Job> cacheManagementService, IImportLogService importLogService, IEventLookupGenerationService eventLookupGenerationService)
            : base(managementService, logger, siteMapXmlService, lookupGenerationService, dataRespositoryService, importConfig, hubClientService, mailService, appCaches, webHostEnvironment, hostingSettings, emailBuilder, cacheManagementService, importLogService, eventLookupGenerationService)
        {
        }
    }
}
