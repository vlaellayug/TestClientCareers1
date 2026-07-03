using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Services;
using Ph.ImageCrops.Configuration;

namespace Ph.ImageCrops.Services
{
    /// <summary>
    /// Represents user-defined crop coordinates from Umbraco's Image Cropper.
    /// Values are percentages (0.0-1.0) representing offsets from each edge.
    /// </summary>
    public record CropCoordinates(decimal X1, decimal Y1, decimal X2, decimal Y2);

    /// <summary>
    /// Service for processing image crops with focal point support
    /// </summary>
    public interface IImageCropProcessor
    {
        /// <summary>
        /// Generate crops for a media item.
        /// </summary>
        /// <param name="mediaId">Media node id</param>
        /// <param name="aliasFilter">
        /// When null or empty, all configured crops are regenerated along with the original WebP.
        /// When provided, only crops matching the filter are regenerated (the original WebP is skipped).
        /// Each token is either a bare alias (<c>Mast</c>) matching every dimension of that alias, or
        /// an alias-with-dimension (<c>Mast:1440x800</c>) matching only that specific crop.
        /// </param>
        Task ProcessMediaCropsAsync(int mediaId, IReadOnlyCollection<string>? aliasFilter = null);

        /// <summary>
        /// Generate a single crop for a media item immediately
        /// </summary>
        Task ProcessSingleCropAsync(int mediaId, string cropAlias, int width, int height);

        /// <summary>
        /// Generate only the original WebP version for a media item
        /// </summary>
        Task ProcessOriginalWebPAsync(int mediaId);
    }

    public class ImageCropProcessor : IImageCropProcessor
    {
        private readonly IMediaService mediaService;
        private readonly MediaFileManager mediaFileManager;
        private readonly IR2CropStorageService storageService;
        private readonly ICloudflareCachePurgeService cachePurgeService;
        private readonly ImageCropConfig settings;
        private readonly ILogger<ImageCropProcessor> logger;

        public ImageCropProcessor(
            IMediaService mediaService,
            MediaFileManager mediaFileManager,
            IR2CropStorageService storageService,
            ICloudflareCachePurgeService cachePurgeService,
            IOptions<ImageCropConfig> settings,
            ILogger<ImageCropProcessor> logger)
        {
            this.mediaService = mediaService;
            this.mediaFileManager = mediaFileManager;
            this.storageService = storageService;
            this.cachePurgeService = cachePurgeService;
            this.settings = settings.Value;
            this.logger = logger;
        }

        public async Task ProcessMediaCropsAsync(int mediaId, IReadOnlyCollection<string>? aliasFilter = null)
        {
            // Get media item
            var media = mediaService.GetById(mediaId) ?? throw new InvalidOperationException($"Media item {mediaId} not found");

            // Verify it's an image
            if (media.ContentType.Alias != "Image")
            {
                throw new InvalidOperationException($"Media item {mediaId} is not an image");
            }

            // Get umbracoFile property
            var umbracoFileValue = media.GetValue("umbracoFile") ?? throw new InvalidOperationException($"Media item {mediaId} has no umbracoFile property");

            // Parse focal point and media path from umbracoFile
            var (focalX, focalY) = ExtractFocalPoint(umbracoFileValue);
            var mediaFolderPath = CropUrlBuilder.ExtractMediaFolderPath(umbracoFileValue);

            if (string.IsNullOrEmpty(mediaFolderPath))
            {
                throw new InvalidOperationException($"Could not determine media folder path for media {mediaId}");
            }

            // Extract user-defined crop coordinates (if any)
            var userDefinedCrops = ExtractUserDefinedCrops(umbracoFileValue);

            // Resolve alias filter into the actual crop definitions to process.
            // Tokens may be bare aliases ("Mast") or dimension-qualified ("Mast:1440x800").
            var isFullPass = aliasFilter == null || aliasFilter.Count == 0;
            HashSet<string>? bareAliases = null;
            HashSet<string>? sizedSpecs = null;

            if (!isFullPass)
            {
                bareAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                sizedSpecs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var token in aliasFilter!)
                {
                    var trimmed = token?.Trim();
                    if (string.IsNullOrEmpty(trimmed)) continue;
                    var colon = trimmed.IndexOf(':');
                    if (colon < 0) bareAliases.Add(trimmed);
                    else sizedSpecs.Add(trimmed);
                }
            }

            var allCrops = settings.EnumerateCrops().ToList();
            var cropsToProcess = isFullPass
                ? allCrops
                : allCrops.Where(c =>
                    bareAliases!.Contains(c.Alias) ||
                    sizedSpecs!.Contains($"{c.Alias}:{c.Width}x{c.Height}"))
                  .ToList();

            logger.LogInformation(
                "Processing crops for media {MediaId} at {FolderPath} with focal point ({FocalX}, {FocalY}), {UserCropCount} user-defined crops, {CropCount} crops targeted (full pass: {FullPass})",
                mediaId, mediaFolderPath, focalX, focalY, userDefinedCrops.Count, cropsToProcess.Count, isFullPass);

            if (cropsToProcess.Count == 0)
            {
                var filterText = bareAliases != null
                    ? string.Join(", ", bareAliases.Concat(sizedSpecs!))
                    : string.Empty;
                logger.LogWarning(
                    "Alias filter for media {MediaId} matched no configured crops. Filter: [{Filter}]",
                    mediaId, filterText);
                return;
            }

            // Get original image stream
            using var originalStream = mediaFileManager.GetFile(media, out var _);
            if (originalStream == null)
            {
                throw new InvalidOperationException($"Could not get file stream for media {mediaId}");
            }

            // Load image with ImageSharp
            using var image = await Image.LoadAsync(originalStream);

            // Extract original filename
            var originalFileName = CropUrlBuilder.ExtractOriginalFileName(umbracoFileValue);

            // Collect all CDN URLs for batched cache purging
            var urlsToPurge = new List<string>();

            // Generate WebP version of original — only on full pass (scoped regens don't touch original)
            if (isFullPass && !string.IsNullOrEmpty(originalFileName) && !originalFileName.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    logger.LogDebug("Generating original WebP for media {MediaId}: {FileName}", mediaId, originalFileName);
                    var originalWebP = await GenerateOriginalWebPAsync(image);
                    var originalWebPUrl = await storageService.UploadOriginalWebPAsync(mediaFolderPath, originalFileName, originalWebP, settings.Quality, purgeCache: false);
                    if (!string.IsNullOrEmpty(originalWebPUrl))
                    {
                        urlsToPurge.Add(originalWebPUrl);
                    }
                    logger.LogInformation("Successfully generated original WebP for media {MediaId}", mediaId);
                }
                catch (Exception ex)
                {
                    // Log error but don't fail the entire job - crops can still be generated
                    logger.LogError(ex, "Failed to generate original WebP for media {MediaId}, continuing with crops", mediaId);
                }
            }
            else if (isFullPass && !string.IsNullOrEmpty(originalFileName))
            {
                logger.LogDebug("Skipping original WebP generation for media {MediaId} - already WebP format", mediaId);
            }

            // Generate each crop in parallel, each task returns the CDN URL
            var cropTasks = cropsToProcess.Select(async cropDef =>
            {
                try
                {
                    // Check if user has defined custom coordinates for this crop
                    userDefinedCrops.TryGetValue(cropDef.Alias.ToLowerInvariant(), out var userCoords);

                    var cropData = await GenerateCropAsync(image, cropDef, focalX, focalY, userCoords);
                    var cropUrl = await storageService.UploadCropAsync(mediaFolderPath, cropDef, cropData, purgeCache: false);

                    logger.LogDebug(
                        "Generated crop {CropAlias} ({Width}x{Height}) for media {MediaId}, user-defined: {IsUserDefined}",
                        cropDef.Alias, cropDef.Width, cropDef.Height, mediaId, userCoords != null);

                    return cropUrl;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex,
                        "Failed to generate crop {CropAlias} for media {MediaId}",
                        cropDef.Alias, mediaId);
                    throw;
                }
            });

            var cropUrls = await Task.WhenAll(cropTasks);

            // Batch purge all URLs in a single API call
            urlsToPurge.AddRange(cropUrls.Where(url => !string.IsNullOrEmpty(url))!);
            if (urlsToPurge.Count > 0 && cachePurgeService.IsEnabled)
            {
                logger.LogInformation("Purging {Count} URLs from Cloudflare cache for media {MediaId}", urlsToPurge.Count, mediaId);
                await cachePurgeService.PurgeUrlsAsync(urlsToPurge);
            }
        }

        public async Task ProcessSingleCropAsync(int mediaId, string cropAlias, int width, int height)
        {
            // Get media item
            var media = mediaService.GetById(mediaId);
            if (media == null)
            {
                throw new InvalidOperationException($"Media item {mediaId} not found");
            }

            // Verify it's an image
            if (media.ContentType.Alias != "Image")
            {
                throw new InvalidOperationException($"Media item {mediaId} is not an image");
            }

            // Find the crop definition with specific dimensions
            var cropDef = settings.EnumerateCrops().FirstOrDefault(c =>
                c.Alias.Equals(cropAlias, StringComparison.OrdinalIgnoreCase) &&
                c.Width == width &&
                c.Height == height);
            if (cropDef == null)
            {
                throw new InvalidOperationException($"Crop '{cropAlias}' with dimensions {width}x{height} not found in configuration");
            }

            // Get umbracoFile property
            var umbracoFileValue = media.GetValue("umbracoFile");
            if (umbracoFileValue == null)
            {
                throw new InvalidOperationException($"Media item {mediaId} has no umbracoFile property");
            }

            // Parse focal point and media path from umbracoFile
            var (focalX, focalY) = ExtractFocalPoint(umbracoFileValue);
            var mediaFolderPath = CropUrlBuilder.ExtractMediaFolderPath(umbracoFileValue);

            if (string.IsNullOrEmpty(mediaFolderPath))
            {
                throw new InvalidOperationException($"Could not determine media folder path for media {mediaId}");
            }

            // Extract user-defined crop coordinates (if any)
            var userDefinedCrops = ExtractUserDefinedCrops(umbracoFileValue);
            userDefinedCrops.TryGetValue(cropDef.Alias.ToLowerInvariant(), out var userCoords);

            logger.LogInformation(
                "Processing single crop {CropAlias} ({Width}x{Height}) for media {MediaId} at {FolderPath}, user-defined: {IsUserDefined}",
                cropAlias, width, height, mediaId, mediaFolderPath, userCoords != null);

            // Get original image stream
            using var originalStream = mediaFileManager.GetFile(media, out var _);
            if (originalStream == null)
            {
                throw new InvalidOperationException($"Could not get file stream for media {mediaId}");
            }

            // Load image with ImageSharp
            using var image = await Image.LoadAsync(originalStream);

            // Generate the crop
            var cropData = await GenerateCropAsync(image, cropDef, focalX, focalY, userCoords);
            await storageService.UploadCropAsync(mediaFolderPath, cropDef, cropData);

            logger.LogInformation(
                "Successfully generated crop {CropAlias} ({Width}x{Height}) for media {MediaId}",
                cropDef.Alias, cropDef.Width, cropDef.Height, mediaId);
        }

        public async Task ProcessOriginalWebPAsync(int mediaId)
        {
            // Get media item
            var media = mediaService.GetById(mediaId);
            if (media == null)
            {
                throw new InvalidOperationException($"Media item {mediaId} not found");
            }

            // Verify it's an image
            if (media.ContentType.Alias != "Image")
            {
                throw new InvalidOperationException($"Media item {mediaId} is not an image");
            }

            // Get umbracoFile property
            var umbracoFileValue = media.GetValue("umbracoFile");
            if (umbracoFileValue == null)
            {
                throw new InvalidOperationException($"Media item {mediaId} has no umbracoFile property");
            }

            var mediaFolderPath = CropUrlBuilder.ExtractMediaFolderPath(umbracoFileValue);
            var originalFileName = CropUrlBuilder.ExtractOriginalFileName(umbracoFileValue);

            if (string.IsNullOrEmpty(mediaFolderPath))
            {
                throw new InvalidOperationException($"Could not determine media folder path for media {mediaId}");
            }

            if (string.IsNullOrEmpty(originalFileName))
            {
                throw new InvalidOperationException($"Could not determine original filename for media {mediaId}");
            }

            logger.LogInformation(
                "Processing original WebP for media {MediaId} at {FolderPath}, file: {FileName}",
                mediaId, mediaFolderPath, originalFileName);

            // Get original image stream
            using var originalStream = mediaFileManager.GetFile(media, out var _);
            if (originalStream == null)
            {
                throw new InvalidOperationException($"Could not get file stream for media {mediaId}");
            }

            // Load image with ImageSharp
            using var image = await Image.LoadAsync(originalStream);

            // Generate WebP version of original
            var originalWebP = await GenerateOriginalWebPAsync(image);
            await storageService.UploadOriginalWebPAsync(mediaFolderPath, originalFileName, originalWebP, settings.Quality);

            logger.LogInformation(
                "Successfully generated original WebP for media {MediaId}",
                mediaId);
        }

        /// <summary>
        /// Generate WebP version of original image (no cropping or resizing)
        /// </summary>
        private async Task<byte[]> GenerateOriginalWebPAsync(Image sourceImage)
        {
            // Clone the image to avoid mutating the original
            using var clonedImage = sourceImage.Clone(ctx => { });

            // Encode as WebP with configured quality
            using var outputStream = new MemoryStream();
            var encoder = new WebpEncoder
            {
                Quality = settings.Quality
            };
            await clonedImage.SaveAsync(outputStream, encoder);

            return outputStream.ToArray();
        }

        /// <summary>
        /// Generate a single crop with focal point aware cropping or user-defined coordinates
        /// </summary>
        private async Task<byte[]> GenerateCropAsync(
            Image sourceImage,
            CropDefinition crop,
            decimal focalX,
            decimal focalY,
            CropCoordinates? userCoordinates)
        {
            using var croppedImage = sourceImage.Clone(ctx =>
            {
                // Calculate crop rectangle - use user coordinates if available, otherwise focal point
                var cropRect = CalculateCropRectangle(
                    sourceImage.Width,
                    sourceImage.Height,
                    crop.Width,
                    crop.Height,
                    focalX,
                    focalY,
                    userCoordinates);

                // Crop and resize
                ctx.Crop(cropRect);
                ctx.Resize(crop.Width, crop.Height);
            });

            // Encode as WebP
            using var outputStream = new MemoryStream();
            var encoder = new WebpEncoder
            {
                Quality = settings.Quality
            };
            await croppedImage.SaveAsync(outputStream, encoder);

            return outputStream.ToArray();
        }

        /// <summary>
        /// Calculate crop rectangle based on user-defined coordinates or focal point
        /// </summary>
        private static Rectangle CalculateCropRectangle(
            int sourceWidth,
            int sourceHeight,
            int targetWidth,
            int targetHeight,
            decimal focalX,
            decimal focalY,
            CropCoordinates? userCoordinates)
        {
            if (userCoordinates != null)
            {
                return CalculateFromUserCoordinates(sourceWidth, sourceHeight, targetWidth, targetHeight, userCoordinates);
            }

            return CalculateFromFocalPoint(sourceWidth, sourceHeight, targetWidth, targetHeight, focalX, focalY);
        }

        /// <summary>
        /// Calculate crop rectangle from user-defined coordinates (x1, y1, x2, y2)
        /// Coordinates are percentages: x1/y1 = offset from left/top, x2/y2 = offset from right/bottom
        /// </summary>
        private static Rectangle CalculateFromUserCoordinates(
            int sourceWidth,
            int sourceHeight,
            int targetWidth,
            int targetHeight,
            CropCoordinates coords)
        {
            var x = (int)(coords.X1 * sourceWidth);
            var y = (int)(coords.Y1 * sourceHeight);
            var width = (int)(sourceWidth * (1 - coords.X1 - coords.X2));
            var height = (int)(sourceHeight * (1 - coords.Y1 - coords.Y2));

            width = Math.Max(1, width);
            height = Math.Max(1, height);

            // Adjust the user crop region to match the target aspect ratio so the
            // subsequent resize doesn't stretch. Center the adjustment within the
            // user's selected area.
            var targetRatio = (double)targetWidth / targetHeight;
            var cropRatio = (double)width / height;

            if (cropRatio > targetRatio)
            {
                var newWidth = (int)(height * targetRatio);
                x += (width - newWidth) / 2;
                width = newWidth;
            }
            else if (cropRatio < targetRatio)
            {
                var newHeight = (int)(width / targetRatio);
                y += (height - newHeight) / 2;
                height = newHeight;
            }

            width = Math.Max(1, width);
            height = Math.Max(1, height);
            x = Math.Clamp(x, 0, sourceWidth - width);
            y = Math.Clamp(y, 0, sourceHeight - height);

            return new Rectangle(x, y, width, height);
        }

        /// <summary>
        /// Calculate crop rectangle based on focal point (original algorithm)
        /// </summary>
        private static Rectangle CalculateFromFocalPoint(
            int sourceWidth,
            int sourceHeight,
            int targetWidth,
            int targetHeight,
            decimal focalX,
            decimal focalY)
        {
            // Calculate target aspect ratio
            var targetRatio = (double)targetWidth / targetHeight;
            var sourceRatio = (double)sourceWidth / sourceHeight;

            Rectangle cropRect;

            if (sourceRatio > targetRatio)
            {
                // Source is wider - crop horizontally
                var newWidth = (int)(sourceHeight * targetRatio);
                var focalPointX = (int)(focalX * sourceWidth);
                var x = Math.Clamp(focalPointX - newWidth / 2, 0, sourceWidth - newWidth);
                cropRect = new Rectangle(x, 0, newWidth, sourceHeight);
            }
            else
            {
                // Source is taller - crop vertically
                var newHeight = (int)(sourceWidth / targetRatio);
                var focalPointY = (int)(focalY * sourceHeight);
                var y = Math.Clamp(focalPointY - newHeight / 2, 0, sourceHeight - newHeight);
                cropRect = new Rectangle(0, y, sourceWidth, newHeight);
            }

            return cropRect;
        }

        /// <summary>
        /// Extract user-defined crop coordinates from umbracoFile property.
        /// Returns a dictionary keyed by lowercase crop alias.
        /// </summary>
        private Dictionary<string, CropCoordinates> ExtractUserDefinedCrops(object? umbracoFileValue)
        {
            var result = new Dictionary<string, CropCoordinates>(StringComparer.OrdinalIgnoreCase);

            try
            {
                if (umbracoFileValue == null)
                {
                    return result;
                }

                var json = umbracoFileValue.ToString();
                if (string.IsNullOrEmpty(json))
                {
                    return result;
                }

                var jObject = JObject.Parse(json);

                if (jObject["crops"] is not JArray crops)
                {
                    return result;
                }

                foreach (var crop in crops)
                {
                    var alias = crop["alias"]?.Value<string>();
                    var coordinates = crop["coordinates"];

                    if (string.IsNullOrEmpty(alias) || coordinates == null)
                    {
                        continue;
                    }

                    var x1 = coordinates["x1"]?.Value<decimal>() ?? 0;
                    var y1 = coordinates["y1"]?.Value<decimal>() ?? 0;
                    var x2 = coordinates["x2"]?.Value<decimal>() ?? 0;
                    var y2 = coordinates["y2"]?.Value<decimal>() ?? 0;

                    // Validate coordinates are in valid range
                    if (x1 + x2 >= 1 || y1 + y2 >= 1)
                    {
                        logger.LogWarning(
                            "Invalid crop coordinates for alias {Alias}: x1={X1}, y1={Y1}, x2={X2}, y2={Y2}",
                            alias, x1, y1, x2, y2);
                        continue;
                    }

                    result[alias.ToLowerInvariant()] = new CropCoordinates(x1, y1, x2, y2);

                    logger.LogDebug(
                        "Found user-defined crop coordinates for {Alias}: x1={X1}, y1={Y1}, x2={X2}, y2={Y2}",
                        alias, x1, y1, x2, y2);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to extract user-defined crops");
            }

            return result;
        }

        /// <summary>
        /// Extract focal point from umbracoFile property (default: center = 0.5, 0.5)
        /// </summary>
        private (decimal x, decimal y) ExtractFocalPoint(object? umbracoFileValue)
        {
            try
            {
                if (umbracoFileValue == null)
                {
                    return (0.5m, 0.5m);
                }

                var json = umbracoFileValue.ToString();
                if (string.IsNullOrEmpty(json))
                {
                    return (0.5m, 0.5m);
                }

                var jObject = JObject.Parse(json);
                var focalX = jObject["focalPoint"]?["left"]?.Value<decimal>() ?? 0.5m;
                var focalY = jObject["focalPoint"]?["top"]?.Value<decimal>() ?? 0.5m;

                return (focalX, focalY);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to extract focal point, using center default");
                return (0.5m, 0.5m);
            }
        }
    }
}
