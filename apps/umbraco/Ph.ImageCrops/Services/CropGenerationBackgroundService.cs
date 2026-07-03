using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.ImageCrops.Configuration;
using Ph.ImageCrops.Data;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.BackgroundJobs;

namespace Ph.ImageCrops.Services
{
    /// <summary>
    /// Background service that polls the queue and processes crop generation jobs.
    /// Implements IRecurringBackgroundJob for proper Umbraco integration with Runtime State checks and MainDom protection.
    /// </summary>
    /// <remarks>
    /// See https://docs.umbraco.com/umbraco-cms/reference/scheduling
    /// </remarks>
    public class CropGenerationBackgroundService : IRecurringBackgroundJob
    {
        private readonly ICropGenerationQueueRepository queueRepository;
        private readonly IImageCropProcessor cropProcessor;
        private readonly ImageCropConfig settings;
        private readonly ILogger<CropGenerationBackgroundService> logger;

        public TimeSpan Period { get; }

        // Runs on all servers
        public ServerRole[] ServerRoles { get => Enum.GetValues<ServerRole>(); }

        /// <summary>
        /// Period doesn't change
        /// </summary>
        public event EventHandler PeriodChanged { add { } remove { } }

        public CropGenerationBackgroundService(
            ICropGenerationQueueRepository queueRepository,
            IImageCropProcessor cropProcessor,
            IOptions<ImageCropConfig> settings,
            ILogger<CropGenerationBackgroundService> logger)
        {
            this.queueRepository = queueRepository;
            this.cropProcessor = cropProcessor;
            this.settings = settings.Value;
            this.logger = logger;

            // Set Period from configuration
            this.Period = TimeSpan.FromSeconds(this.settings.Processing.PollingIntervalSeconds);
        }

        public async Task RunJobAsync()
        {
            if (!settings.Enabled)
            {
                logger.LogDebug("Image crop generation is disabled in configuration");
                return;
            }

            try
            {
                await ProcessNextJobAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing crop generation queue");
                // Don't rethrow - let Umbraco handle retry via scheduling
            }
        }

        private async Task ProcessNextJobAsync()
        {
            var job = queueRepository.GetNextPending();
            if (job == null)
            {
                return;
            }

            // Parse optional crop alias filter (null => full regen)
            var aliasFilter = string.IsNullOrWhiteSpace(job.CropAliases)
                ? null
                : job.CropAliases.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            logger.LogInformation(
                "Processing crop generation job {JobId} for media {MediaId} (scope: {Scope})",
                job.Id, job.MediaId, aliasFilter == null ? "all crops" : string.Join(",", aliasFilter));

            // Mark as processing
            queueRepository.MarkProcessing(job.Id);

            try
            {
                // Process crops for this media (optionally scoped to specific aliases)
                await cropProcessor.ProcessMediaCropsAsync(job.MediaId, aliasFilter);

                // Mark as complete
                queueRepository.MarkComplete(job.Id);

                logger.LogInformation(
                    "Completed crop generation job {JobId} for media {MediaId}",
                    job.Id, job.MediaId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Failed crop generation job {JobId} for media {MediaId} (retry {RetryCount}/{MaxRetry})",
                    job.Id, job.MediaId, job.RetryCount + 1, settings.Processing.MaxRetryCount);

                // Mark as failed (repository will handle retry logic)
                queueRepository.MarkFailed(
                    job.Id,
                    ex.Message,
                    settings.Processing.MaxRetryCount);
            }
        }
    }
}
