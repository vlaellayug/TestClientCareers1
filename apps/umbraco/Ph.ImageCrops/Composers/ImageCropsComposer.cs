using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.ImageCrops.Configuration;
using Ph.ImageCrops.Data;
using Ph.ImageCrops.Notifications;
using Ph.ImageCrops.Services;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;

namespace Ph.ImageCrops.Composers
{
    /// <summary>
    /// Main composer for Ph.ImageCrops module
    /// Registers all services and notification handlers
    /// </summary>
    public class ImageCropsComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Register configuration
            builder.Services.Configure<ImageCropConfig>(
                builder.Config.GetPhSection(ImageCropConfig.ConfigSectionName));
            builder.Services.Configure<CloudflareCachePurgeConfig>(
                builder.Config.GetPhSection(CloudflareCachePurgeConfig.ConfigSectionName));

            // Register repositories
            builder.Services.AddSingleton<ICropGenerationQueueRepository, CropGenerationQueueRepository>();

            // Register services
            builder.Services.AddSingleton<ICloudflareCachePurgeService, CloudflareCachePurgeService>();
            builder.Services.AddSingleton<IR2CropStorageService, R2CropStorageService>();
            builder.Services.AddSingleton<IImageCropProcessor, ImageCropProcessor>();
            builder.Services.AddSingleton<ICropUrlBuilder, CropUrlBuilder>();

            // Register background service
            builder.Services.AddRecurringBackgroundJob<CropGenerationBackgroundService>();

            // Register notification handlers
            builder.AddNotificationHandler<MediaSavedNotification, MediaSavedNotificationHandler>();
            builder.AddNotificationHandler<MediaDeletedNotification, MediaDeletedNotificationHandler>();
        }
    }
}
