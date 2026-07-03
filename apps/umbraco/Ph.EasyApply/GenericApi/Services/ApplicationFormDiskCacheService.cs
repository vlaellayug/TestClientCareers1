using System.Text.Json;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Helpers;
using Ph.EasyApply.Abstractions.Models;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.EasyApply.GenericApi.Services
{
    public sealed class ApplicationFormDiskCacheService : IApplicationFormDiskCacheService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { IgnoreReadOnlyProperties = false };

        private readonly ICacheManagementService<AzureJob>? cacheManagementService;
        private readonly ILogger<ApplicationFormDiskCacheService> logger;

        public ApplicationFormDiskCacheService(IEnumerable<ICacheManagementService<AzureJob>> cacheManagementServices, ILogger<ApplicationFormDiskCacheService> logger)
        {
            this.cacheManagementService = cacheManagementServices.FirstOrDefault();
            this.logger = logger;
        }

        public async Task<ApplicationFormResponse?> GetAsync(string jobId, string? languageCode, CancellationToken ct)
        {
            if (cacheManagementService is null)
            {
                return null;
            }

            var path = cacheManagementService.GetAbsolutePathToCachedApplicationForm(jobId, languageCode);

            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                await using var fs = new FileStream(path, new FileStreamOptions
                {
                    Access = FileAccess.Read,
                    Mode = FileMode.Open,
                    Share = FileShare.Read,
                    Options = FileOptions.Asynchronous | FileOptions.SequentialScan
                });

                var form = await JsonSerializer.DeserializeAsync<ApplicationFormResponse>(fs, JsonOptions, ct);
                logger.LogDebug("Read Easy Apply form from disk cache at {path}", path);
                return form;
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Error deserializing Easy Apply form JSON from {path}", path);
                await TryDeleteIfBadAsync(path, ct);
                return null;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error reading cached Easy Apply form JSON from {path}", path);
                return null;
            }
        }

        public async Task SetAsync(string jobId, string? languageCode, ApplicationFormResponse form, CancellationToken ct)
        {
            if (cacheManagementService is null)
            {
                return;
            }

            var folder = cacheManagementService.GetCacheFolderNameFor(jobId);
            var folderPath = cacheManagementService.CreateCacheFolder(folder);
            var path = cacheManagementService.GetPathToCachedApplicationForm(jobId, folderPath, languageCode);

            try
            {
                await using var fs = new FileStream(path, new FileStreamOptions
                {
                    Access = FileAccess.Write,
                    Mode = FileMode.Create,
                    Share = FileShare.None,
                    Options = FileOptions.Asynchronous | FileOptions.SequentialScan
                });

                await JsonSerializer.SerializeAsync(fs, form, JsonOptions, ct);
                await fs.FlushAsync(ct);
                logger.LogDebug("Wrote Easy Apply form to disk cache at {path}", path);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error writing Easy Apply form JSON cache to {path}", path);
            }
        }

        private static async Task TryDeleteIfBadAsync(string path, CancellationToken ct)
        {
            try
            {
                await IOHelper.DeleteFileWithRetriesAsync(path, cancellationToken: ct);
            }
            catch
            {
                // Best-effort corrupt cache cleanup.
            }
        }
    }
}
