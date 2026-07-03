using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Ph.ImageCrops.Configuration;
using Ph.ImageCrops.Data;
using Ph.ImageCrops.Services;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ph.ImageCrops.Notifications
{
    /// <summary>
    /// Handles media deleted notifications to clean up crops from R2
    /// </summary>
    public class MediaDeletedNotificationHandler : INotificationHandler<MediaDeletedNotification>
    {
        private readonly ICropGenerationQueueRepository queueRepository;
        private readonly IR2CropStorageService storageService;
        private readonly IOptions<ImageCropConfig> settings;
        private readonly ILogger<MediaDeletedNotificationHandler> logger;

        public MediaDeletedNotificationHandler(
            ICropGenerationQueueRepository queueRepository,
            IR2CropStorageService storageService,
            IOptions<ImageCropConfig> settings,
            ILogger<MediaDeletedNotificationHandler> logger)
        {
            this.queueRepository = queueRepository;
            this.storageService = storageService;
            this.settings = settings;
            this.logger = logger;
        }

        public void Handle(MediaDeletedNotification notification)
        {
            if (!settings.Value.Enabled)
            {
                return;
            }

            foreach (var media in notification.DeletedEntities)
            {
                // Only process image media types
                if (media.ContentType.Alias != "Image")
                {
                    continue;
                }

                // Get the media folder path and filename from umbracoFile
                var umbracoFileValue = media.GetValue("umbracoFile");
                var mediaFolderPath = CropUrlBuilder.ExtractMediaFolderPath(umbracoFileValue);
                var originalFileName = CropUrlBuilder.ExtractOriginalFileName(umbracoFileValue);

                if (string.IsNullOrEmpty(mediaFolderPath))
                {
                    logger.LogWarning(
                        "Could not determine media folder path for deleted media {MediaId}, skipping crop cleanup",
                        media.Id);
                    continue;
                }

                logger.LogInformation(
                    "Cleaning up crops and original WebP for deleted media {MediaId} ({MediaName}) at {FolderPath}",
                    media.Id, media.Name, mediaFolderPath);

                try
                {
                    // Remove from queue
                    queueRepository.DeleteByMediaId(media.Id);

                    // Delete all crops and original WebP from R2
                    storageService.DeleteAllCropsAsync(mediaFolderPath, originalFileName).GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to clean up crops for media {MediaId}", media.Id);
                }
            }
        }
    }
}
