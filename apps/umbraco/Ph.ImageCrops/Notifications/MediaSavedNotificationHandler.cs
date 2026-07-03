using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Ph.ImageCrops.Configuration;
using Ph.ImageCrops.Data;
using Ph.ImageCrops.Services;

namespace Ph.ImageCrops.Notifications
{
    /// <summary>
    /// Handles media saved notifications by regenerating crops immediately, so the new crop
    /// bytes are in R2 before the save returns and any cache-busted URL is served (issue #1104).
    /// If the inline regeneration fails, the job is enqueued so the background service retries.
    /// </summary>
    public class MediaSavedNotificationHandler : INotificationHandler<MediaSavedNotification>
    {
        private readonly IImageCropProcessor cropProcessor;
        private readonly ICropGenerationQueueRepository queueRepository;
        private readonly IOptions<ImageCropConfig> settings;
        private readonly ILogger<MediaSavedNotificationHandler> logger;

        public MediaSavedNotificationHandler(
            IImageCropProcessor cropProcessor,
            ICropGenerationQueueRepository queueRepository,
            IOptions<ImageCropConfig> settings,
            ILogger<MediaSavedNotificationHandler> logger)
        {
            this.cropProcessor = cropProcessor;
            this.queueRepository = queueRepository;
            this.settings = settings;
            this.logger = logger;
        }

        public void Handle(MediaSavedNotification notification)
        {
            if (!settings.Value.Enabled)
            {
                return;
            }

            // Only regenerate for images whose crop-relevant data actually changed in this save.
            // The file src, focal point, and crop coordinates all live in the umbracoFile property,
            // so WasPropertyDirty("umbracoFile") covers a replaced file, a moved focal point, and
            // edited crop coordinates, while skipping unrelated saves (alt text, name, no-op re-save).
            var changedImages = notification.SavedEntities
                .Where(media => media.ContentType.Alias == "Image"
                    && media.GetValue("umbracoFile") != null
                    && media.WasPropertyDirty("umbracoFile"))
                .ToList();

            if (changedImages.Count == 0)
            {
                return;
            }

            // Bulk saves (e.g. media imports) would block the save for too long if every image were
            // regenerated inline, so above a threshold the whole batch is deferred to the background
            // service. The brief stale-image window is acceptable for bulk operations; issue #1104
            // targets the single-editor replace / focal-point flow, which stays inline.
            if (changedImages.Count > settings.Value.Processing.MaxInlineRegenerationBatchSize)
            {
                logger.LogInformation(
                    "{Count} images changed in one save (above inline threshold {Threshold}); queueing crop regeneration for background processing",
                    changedImages.Count, settings.Value.Processing.MaxInlineRegenerationBatchSize);

                foreach (var media in changedImages)
                {
                    queueRepository.Enqueue(media.Id, media.Key);
                }

                return;
            }

            foreach (var media in changedImages)
            {
                try
                {
                    logger.LogInformation(
                        "Regenerating crops for media {MediaId} ({MediaName})",
                        media.Id, media.Name);

                    // Regenerate inline (full pass: all crops + original WebP) so R2 holds the new
                    // bytes before the save returns. Safe to block here: ASP.NET Core has no
                    // synchronization context, and Umbraco already block-waits on saved handlers.
                    cropProcessor.ProcessMediaCropsAsync(media.Id).GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    // Don't fail the save. Fall back to the queue so the background service retries.
                    logger.LogError(ex,
                        "Inline crop regeneration failed for media {MediaId} ({MediaName}); enqueueing for background retry",
                        media.Id, media.Name);

                    queueRepository.Enqueue(media.Id, media.Key);
                }
            }
        }
    }
}
