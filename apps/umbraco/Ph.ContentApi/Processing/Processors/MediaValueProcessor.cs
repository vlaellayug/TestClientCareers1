using System.Reflection;
using Microsoft.Extensions.Options;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Models;
using Ph.ImageCrops.Configuration;
using Ph.ImageCrops.Services;
using Umbraco.Cms.Core.Models;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Processes MediaWithCrops objects and converts them to structured MediaItem objects.
    /// </summary>
    public class MediaValueProcessor : BaseValueProcessor
    {
        private readonly ICropUrlBuilder cropUrlBuilder;
        private readonly IOptions<ImageCropConfig> imageCropConfig;

        public MediaValueProcessor(ICropUrlBuilder cropUrlBuilder, IOptions<ImageCropConfig> imageCropConfig)
        {
            this.cropUrlBuilder = cropUrlBuilder;
            this.imageCropConfig = imageCropConfig;
        }

        /// <summary>
        /// Determines if this processor can handle MediaWithCrops types.
        /// </summary>
        /// <param name="value">The value to check (used for type inspection)</param>
        /// <param name="valueType">The type to evaluate for compatibility</param>
        /// <returns>True if the type is MediaWithCrops</returns>
        protected override bool CanHandleSingleValue(object value, Type valueType)
        {
            return typeof(MediaWithCrops).IsAssignableFrom(valueType);
        }

        /// <summary>
        /// Asynchronously processes a single MediaWithCrops object into a structured MediaItem representation.
        /// </summary>
        /// <param name="value">The MediaWithCrops object to process</param>
        /// <param name="context">The processing context containing property information</param>
        /// <param name="propertyInfo">Optional property information for attribute-based processing</param>
        /// <returns>A MediaItem object containing media properties, or null if input is not MediaWithCrops</returns>
        protected override Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            if (value is not MediaWithCrops media)
                return Task.FromResult<object?>(null);

            var mediaUrl = media.Url() ?? string.Empty;

            // Try to extract image-specific data from umbracoFile
            // This works because only images (with Image Cropper) have JSON with extractable paths
            var umbracoFile = media.Value("umbracoFile");
            var mediaFolderPath = CropUrlBuilder.ExtractMediaFolderPath(umbracoFile);
            var originalFileName = CropUrlBuilder.ExtractOriginalFileName(umbracoFile);
            var hasCropData = !string.IsNullOrEmpty(mediaFolderPath) && !string.IsNullOrEmpty(originalFileName);

            // Version token derived from the media's last-modified date. Appended as ?v= to every
            // emitted URL so the browser refetches when the image is replaced or its focal point /
            // crop coordinates change, even though the underlying R2 key stays the same (issue #1104).
            var version = media.UpdateDate;

            var item = new MediaItem
            {
                Id = media.Id,
                Name = media.Name ?? string.Empty,
                Url = CropUrlBuilder.AppendCacheBuster(
                    hasCropData
                        ? this.cropUrlBuilder.BuildOriginalWebPUrl(mediaFolderPath!, originalFileName!, this.imageCropConfig.Value.Quality)
                        : mediaUrl,
                    version),
                MediaType = media.ContentType?.Alias,
                AltText = media.Value<string>("altText"),
                Width = media.Value<int?>("umbracoWidth"),
                Height = media.Value<int?>("umbracoHeight")
            };

            // Only populate crops if we have valid crop data (i.e., it's an image with Image Cropper)
            if (hasCropData)
            {
                var requestedCrops = propertyInfo?.GetCustomAttributes<CropAttribute>(inherit: true).ToArray() ?? [];

                foreach (var cropDef in this.imageCropConfig.Value.EnumerateCrops())
                {
                    // When [Crop] attributes are present, only emit crops that match one of them (by alias + width + height).
                    // Each matching attribute produces its own entry, so the same size can be tagged for multiple devices.
                    // When no attributes are present, fall back to returning every configured crop tagged as "All".
                    var matches = requestedCrops
                        .Where(c => c.CropAlias == cropDef.Alias && c.Width == cropDef.Width && c.Height == cropDef.Height)
                        .ToArray();

                    if (requestedCrops.Length > 0 && matches.Length == 0)
                    {
                        continue;
                    }

                    var cropUrl = this.cropUrlBuilder.BuildCropUrl(mediaFolderPath!, cropDef);
                    if (string.IsNullOrEmpty(cropUrl))
                    {
                        continue;
                    }

                    cropUrl = CropUrlBuilder.AppendCacheBuster(cropUrl, version);

                    if (matches.Length > 0)
                    {
                        foreach (var attr in matches)
                        {
                            item.Crops.Add(new CropInfo
                            {
                                Url = cropUrl,
                                CropAlias = cropDef.Alias,
                                Width = cropDef.Width,
                                Height = cropDef.Height,
                                Device = attr.Device.ToString(),
                                Layout = attr.Layout.ToString(),
                            });
                        }
                    }
                    else
                    {
                        item.Crops.Add(new CropInfo
                        {
                            Url = cropUrl,
                            CropAlias = cropDef.Alias,
                            Width = cropDef.Width,
                            Height = cropDef.Height,
                            Device = CropDevice.All.ToString(),
                            Layout = CropLayout.None.ToString(),
                        });
                    }
                }
            }

            return Task.FromResult<object?>(item);
        }
    }
}
