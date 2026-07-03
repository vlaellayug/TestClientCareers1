using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Helpers;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Base class for job services that use disk caching
    /// </summary>
    public abstract class DiskCachedJobServiceBase : ICachedJobService
    {
        protected readonly ILogger<DiskCachedJobServiceBase> logger;

        /// <summary>
        /// Basic loose santity check for job IDs. The <see cref="BasePackage.Services.IValidIdentifierService"/> does the main check.
        /// </summary>
        protected static bool IsValidId(string? id) => !string.IsNullOrWhiteSpace(id) && id.Length is >= 1 and <= 64;

        /// <summary>
        /// Cache key for in-memory caching of job details
        /// </summary>
        protected static string MemKey(string id, string culture, bool includeRelated) => $"{id}:{culture}:{includeRelated}";

        /// <summary>
        /// Gets the default memory cache entry options. This is used for short-term caching of jobs to avoid hitting disk too often.
        /// </summary>
        protected static readonly MemoryCacheEntryOptions MemoryCacheEntryOptions = new()
        {
            SlidingExpiration = TimeSpan.FromMinutes(1)
        };

        protected DiskCachedJobServiceBase(ILogger<DiskCachedJobServiceBase> logger)
        {
            this.logger = logger;
        }

        /// <summary>
        /// Gets a job by ID, optionally including related jobs, using cache.
        /// </summary>
        /// <param name="currentJob">The current job detail model</param>
        /// <param name="id">The job ID</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="culture">The current culture code</param>
        /// <param name="relatedJobs">Whether to include related jobs</param>
        /// <param name="cancellationToken">A cancellation token</param>
        /// <returns>An updated job detail model</returns>
        public abstract Task<JobDetail?> GetJobById(JobDetail currentJob, string id, HttpRequest request, string culture, bool relatedJobs = true, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a job by ID from the underlying service using cache.
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <param name="ct">A cancellation token</param>
        /// <returns>An Azure Job model</returns>
        public abstract Task<AzureJob?> GetJobById(string id, CancellationToken ct = default);

        protected async Task<T?> TryReadJsonAsync<T>(string path, JsonSerializerOptions opts, CancellationToken ct)
        {
            try
            {
                await using var fs = new FileStream(path, new FileStreamOptions
                {
                    Access = FileAccess.Read,
                    Mode = FileMode.Open,
                    Share = FileShare.Read,
                    Options = FileOptions.Asynchronous | FileOptions.SequentialScan
                });

                return await JsonSerializer.DeserializeAsync<T>(fs, opts, ct);
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Error deserializing job JSON from {path}", path);
                await TryDeleteIfBadAsync(path, ct);
                return default;
            }
            // Catch cancellation first to bypass the error log, as not a "real" error
            catch (OperationCanceledException)
            {
                // Do not log this. We rethrow so the request pipeline stops processing
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error reading cached job JSON from {path}", path);
                return default;
            }
        }

        protected async Task<bool> TryWriteJsonAsync<T>(string path, T value, JsonSerializerOptions options, CancellationToken ct)
        {
            try
            {
                await using var fs = new FileStream(path, new FileStreamOptions
                {
                    Access = FileAccess.Write,
                    Mode = FileMode.Create, // overwrite corrupt cache atomically
                    Share = FileShare.None,
                    Options = FileOptions.Asynchronous | FileOptions.SequentialScan
                });

                await JsonSerializer.SerializeAsync(fs, value!, options, ct);
                await fs.FlushAsync(ct);
                return true;
            }
            // Catch cancellation first to bypass the error log, as not a "real" error
            catch (OperationCanceledException)
            {
                // Do not log this. We rethrow so the request pipeline stops processing
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error writing job JSON cache to {path}", path);
                return false;
            }
        }

        protected static async Task TryDeleteIfBadAsync(string path, CancellationToken ct)
        {
            try
            {
                await IOHelper.DeleteFileWithRetriesAsync(path, cancellationToken: ct);
            }
            catch
            {
                // swallow: best-effort cache cleanup
            }
        }
    }
}
