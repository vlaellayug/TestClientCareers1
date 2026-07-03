using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Import.Services;
using Ph.BasePackage.Core;
using Ph.BasePackage.Email;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Geocoding.Services;
using Ph.Import.Core;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;

namespace Ph.Import.Ats.FakeAts
{
    /// <summary>
    /// Fake importer service.
    /// </summary>
    /// <remarks>
    /// This also demonstrates how to opt an integration into geocoding: inject <see cref="IGeocodingService"/>
    /// and persist the cache once on finish. The cache loads itself lazily on first use, so no load wiring
    /// is needed, and the save is a no-op when geocoding is disabled or nothing was geocoded.
    /// </remarks>
    public class FakeJobImportService<N> : AzureImportService<N> where N : class, INewContent
    {
        private readonly IGeocodingService geocodingService;

        public FakeJobImportService(IContentManagementService<AzureJob, N> managementService, ILogger<FakeJobImportService<N>> logger, ISiteMapXmlService<AzureJob> siteMapXmlService,
            ILookupGenerationService<AzureJob> lookupGenerationService, IDataRespositoryService<AzureJob> azureDataService, IOptions<ImportConfig> importConfig,
            IImportHubClientService hubClientService, IMailService mailService, AppCaches appCaches, IWebHostEnvironment webHostEnvironment, IOptionsMonitor<HostingSettings> hostingSettings,
            IEmailBuilder emailBuilder, ICacheManagementService<AzureJob> cacheManagementService, IImportLogService importLogService, IEventLookupGenerationService eventLookupGenerationService,
            IGeocodingService geocodingService)
            : base(managementService, logger, siteMapXmlService, lookupGenerationService, azureDataService, importConfig, hubClientService, mailService, appCaches, webHostEnvironment,
                  hostingSettings, emailBuilder, cacheManagementService, importLogService, eventLookupGenerationService)
        {
            this.geocodingService = geocodingService ?? throw new ArgumentNullException(nameof(geocodingService));

            // Opt-in to geocoding: announce it at the start (so the log/live feed shows it's active) and
            // persist any cache entries accumulated during the import on finish. The cache is loaded lazily
            // on first use and the save is a no-op when geocoding is disabled.
            this.OnImportStartingAsync += AnnounceGeocodingAsync;
            this.OnImportFinishAsync += async (_, _) => await this.geocodingService.SaveCacheAsync();
        }

        private async Task AnnounceGeocodingAsync(object? sender, ImportEventArgs e)
        {
            if (!geocodingService.IsAvailable || e.Response is null)
            {
                return;
            }

            var alert = new AlertModel(AlertType.Info, "Geocoding is enabled - locations without coordinates will be geocoded during this import.");
            await e.Response.Result.Messages.AddAndLiveLogAsync(alert, logger, hubClientService);
        }
    }
}
