using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Service for the common dashboard maintenance tasks
    /// </summary>
    public abstract class DashboardMaintenanceServiceBase : IDashboardMaintenanceService
    {
        protected readonly IWebHostEnvironment webHostEnvironment;
        protected readonly IOptions<ImportConfig> importConfig;
        protected readonly IAtsConfigService atsConfigService;
        private readonly IRawAtsResponseService rawAtsResponseService;
        protected readonly IImportCapabilitiesService? capabilitiesService;

        public DashboardMaintenanceServiceBase(IWebHostEnvironment webHostEnvironment, IOptions<ImportConfig> importConfig, IAtsConfigService atsConfigService, IRawAtsResponseService rawAtsResponseService, IImportCapabilitiesService? capabilitiesService = null)
        {
            this.webHostEnvironment = webHostEnvironment;
            this.importConfig = importConfig;
            this.atsConfigService = atsConfigService;
            this.rawAtsResponseService = rawAtsResponseService;
            this.capabilitiesService = capabilitiesService;
        }

        public virtual string GetAtsConfig() => this.atsConfigService.GetConfigJson();

        public abstract DashboardConfig GetImportConfig();

        public abstract Task<IEnumerable<AlertModel>> RegenerateLookups(HttpRequest request, CancellationToken cancellationToken = default);

        public abstract Task<IEnumerable<AlertModel>> VerifyJobCache(CancellationToken cancellationToken = default);

        public virtual async Task<IEnumerable<AlertModel>> ClearJobCache(CancellationToken cancellationToken = default)
        {
            var cacheDirectory = webHostEnvironment.MapPathPhDataRoot(importConfig.Value.JobCacheDirectory);

            var results = new List<AlertModel>();

            if (Directory.Exists(cacheDirectory))
            {
                if (await BasePackage.Helpers.IOHelper.DeleteDirectoryRecursivelyWithRetriesAsync(cacheDirectory, recreate: true, cancellationToken: cancellationToken))
                {
                    results.Add(new AlertModel(AlertType.Success, $"Deleted the job cache directory at {cacheDirectory}..."));
                }
                else
                {
                    results.Add(new AlertModel(AlertType.Danger, $"An error occured attempting to delete the job cache directory at {cacheDirectory}. Check the logs."));
                }
            }
            else
            {
                results.Add(new AlertModel(AlertType.Info, $"The cache directory at {cacheDirectory} didn't exist so nothing to clear!"));
            }

            return results;
        }

        public async Task<string> GetImportLog(CancellationToken cancellationToken = default)
        {
            string logFile = webHostEnvironment.MapPathPhDataRoot(this.importConfig.Value.LogFileDirectory, this.importConfig.Value.LogFileJsonName);
            string content;

            if (File.Exists(logFile))
            {
                content = await File.ReadAllTextAsync(logFile, cancellationToken);
            }
            else
            {
                var alerts = new List<AlertModel>()
                {
                    new(AlertType.Danger, $"No import log file currently exists at {logFile}. This means the import has never been performed before or the log file has been deleted or couldn't be written to.")
                };

                content = JsonSerializer.Serialize(alerts);
            }

            return content;
        }

        public bool SupportsRawResponse => rawAtsResponseService.SupportsRawResponse;

        public async Task<IActionResult> GetRawAtsResponse(CancellationToken cancellationToken = default) => await rawAtsResponseService.GetRawAtsResponse(cancellationToken);

        public virtual object? GetSearchState() => "Not Supported";
    }
}
