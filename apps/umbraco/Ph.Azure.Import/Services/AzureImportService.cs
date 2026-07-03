using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Core;
using Ph.BasePackage.Email;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// Service for running an import of jobs from an external data source (ATS) into Azure Search Index
    /// </summary>
    /// <remarks>
    /// See the <see cref="ImportServiceBase{T, N}"/> for where most of the work is done
    /// </remarks>
    public class AzureImportService<N> : ImportServiceBase<AzureJob, N>
        where N : class, INewContent
    {
        public AzureImportService(IContentManagementService<AzureJob, N> managementService, ILogger<AzureImportService<N>> logger, ISiteMapXmlService<AzureJob> siteMapXmlService,
            ILookupGenerationService<AzureJob> lookupGenerationService, IDataRespositoryService<AzureJob> azureDataService, IOptions<ImportConfig> importConfig, IImportHubClientService hubClientService,
            IMailService mailService, AppCaches appCaches, IWebHostEnvironment webHostEnvironment, IOptionsMonitor<HostingSettings> hostingSettings, IEmailBuilder emailBuilder,
            ICacheManagementService<AzureJob> cacheManagementService, IImportLogService importLogService, IEventLookupGenerationService eventLookupGenerationService)
            : base(managementService, logger, siteMapXmlService,
                lookupGenerationService, azureDataService, importConfig, hubClientService,
                mailService, appCaches, webHostEnvironment, hostingSettings, emailBuilder,
                cacheManagementService, importLogService, eventLookupGenerationService)
        {
        }

        public override async Task ClearCachesAsync(ImportResponse response, List<AzureJob> jobs, CancellationToken cancellationToken = default)
        {
            await base.ClearCachesAsync(response, jobs, cancellationToken);

            var now = DateTime.Now;
            var keySum = importConfig.RunKey.ToCharArray().Sum(x => x);
            var dayToCheck = keySum % 6; // deterministic day of week based on run key. Adds some variance so caches aren't all cleared exactly same time.
            var hourToCheck = keySum % 4; // same for hour

            if ((int)now.DayOfWeek == dayToCheck && now.Hour == hourToCheck) // only verify the entire job cache once a week early in morning
            {
                var responses = await cacheManagementService.VerifyCacheAsync(jobs, x => x.Id, cancellationToken);
                response.Result.Messages.AddRange(responses);
            }
        }
    }
}
