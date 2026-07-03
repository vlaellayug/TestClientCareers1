using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Ph.ImageCrops.Configuration;
using Ph.ImageCrops.Data;
using Ph.ImageCrops.Services;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.ImageCrops.Controllers
{
    /// <summary>
    /// API controller for crop generation dashboard
    /// </summary>
    [PluginController("PhImageCrops")]
    public sealed class ImageCropsApiController : UmbracoAuthorizedJsonController
    {
        private readonly ICropGenerationQueueRepository queueRepository;
        private readonly ICropUrlBuilder cropUrlBuilder;
        private readonly IMediaService mediaService;
        private readonly ImageCropConfig settings;
        private readonly IImageCropProcessor cropProcessor;

        public ImageCropsApiController(
            ICropGenerationQueueRepository queueRepository,
            ICropUrlBuilder cropUrlBuilder,
            IMediaService mediaService,
            IOptions<ImageCropConfig> settings,
            IImageCropProcessor cropProcessor)
        {
            this.queueRepository = queueRepository;
            this.cropUrlBuilder = cropUrlBuilder;
            this.mediaService = mediaService;
            this.settings = settings.Value;
            this.cropProcessor = cropProcessor;
        }

        /// <summary>
        /// Get queue statistics
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/GetStats
        /// </remarks>
        [HttpGet]
        public QueueStats GetStats()
        {
            return queueRepository.GetStats();
        }

        /// <summary>
        /// Get failed jobs with details
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/GetFailed
        /// </remarks>
        [HttpGet]
        public List<CropGenerationQueueItem> GetFailed(int count = 50)
        {
            return queueRepository.GetFailed(count);
        }

        /// <summary>
        /// Get processing jobs with details
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/GetProcessing
        /// </remarks>
        [HttpGet]
        public List<CropGenerationQueueItem> GetProcessing(int count = 50)
        {
            return queueRepository.GetProcessing(count);
        }

        /// <summary>
        /// Retry a failed job
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/RetryJob
        /// </remarks>
        [HttpPost]
        public IActionResult RetryJob(int mediaId)
        {
            var item = queueRepository.GetByMediaId(mediaId);
            if (item == null)
            {
                return NotFound();
            }

            // Reset to pending to retry, preserving any crop alias scope the original job had
            var aliases = ParseAliasList(item.CropAliases);
            queueRepository.Enqueue(item.MediaId, item.MediaKey, aliases);

            return Ok();
        }

        /// <summary>
        /// Get status for a specific media item
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/GetMediaStatus
        /// </remarks>
        [HttpGet]
        public CropGenerationQueueItem? GetMediaStatus(int mediaId)
        {
            return queueRepository.GetByMediaId(mediaId);
        }

        /// <summary>
        /// Get all crop details for a media item including URLs
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/GetMediaCrops
        /// </remarks>
        [HttpGet]
        public IActionResult GetMediaCrops(int mediaId)
        {
            var media = mediaService.GetById(mediaId);
            if (media == null)
            {
                return NotFound();
            }

            // Only for images
            if (media.ContentType.Alias != "Image")
            {
                return BadRequest("Media item is not an image");
            }

            var status = queueRepository.GetByMediaId(mediaId);
            var umbracoFileValue = media.GetValue("umbracoFile");

            var crops = new List<object>();

            foreach (var crop in settings.EnumerateCrops())
            {
                string? url = cropUrlBuilder.BuildCropUrl(media, crop);

                crops.Add(new
                {
                    alias = crop.Alias,
                    width = crop.Width,
                    height = crop.Height,
                    url
                });
            }

            // Get original WebP URL if we can extract the filename
            var mediaFolderPath = CropUrlBuilder.ExtractMediaFolderPath(umbracoFileValue);
            var originalFileName = CropUrlBuilder.ExtractOriginalFileName(umbracoFileValue);
            string? originalWebPUrl = null;

            if (!string.IsNullOrEmpty(mediaFolderPath) && !string.IsNullOrEmpty(originalFileName))
            {
                originalWebPUrl = cropUrlBuilder.BuildOriginalWebPUrl(mediaFolderPath, originalFileName, settings.Quality);
            }

            return Ok(new
            {
                mediaId,
                mediaFolderPath,
                status,
                crops,
                originalWebPUrl
            });
        }

        /// <summary>
        /// Regenerate a specific crop for a media item
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/RegenerateCrop
        /// </remarks>
        [HttpPost]
        public async Task<IActionResult> RegenerateCrop(int mediaId, string cropAlias, int width, int height)
        {
            var media = mediaService.GetById(mediaId);
            if (media == null)
            {
                return NotFound();
            }

            // Verify crop with specific dimensions exists
            var crop = settings.EnumerateCrops().FirstOrDefault(c =>
                c.Alias.Equals(cropAlias, StringComparison.OrdinalIgnoreCase) &&
                c.Width == width &&
                c.Height == height);
            if (crop == null)
            {
                return BadRequest($"Crop '{cropAlias}' with dimensions {width}x{height} not found in configuration");
            }

            try
            {
                // Generate the specific crop immediately
                await cropProcessor.ProcessSingleCropAsync(mediaId, cropAlias, width, height);

                // Return the updated URL
                var url = cropUrlBuilder.BuildCropUrl(media, crop);
                return Ok(new { success = true, url });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Regenerate only the original WebP for a media item
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/RegenerateOriginalWebP
        /// </remarks>
        [HttpPost]
        public async Task<IActionResult> RegenerateOriginalWebP(int mediaId)
        {
            var media = mediaService.GetById(mediaId);
            if (media == null)
            {
                return NotFound();
            }

            try
            {
                // Generate the original WebP immediately
                await cropProcessor.ProcessOriginalWebPAsync(mediaId);

                // Get the updated URL
                var umbracoFileValue = media.GetValue("umbracoFile");
                var mediaFolderPath = CropUrlBuilder.ExtractMediaFolderPath(umbracoFileValue);
                var originalFileName = CropUrlBuilder.ExtractOriginalFileName(umbracoFileValue);

                string? url = null;
                if (!string.IsNullOrEmpty(mediaFolderPath) && !string.IsNullOrEmpty(originalFileName))
                {
                    url = cropUrlBuilder.BuildOriginalWebPUrl(mediaFolderPath, originalFileName, settings.Quality);
                }

                return Ok(new { success = true, url });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Regenerate all crops for a media item
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/RegenerateAllCrops
        /// </remarks>
        [HttpPost]
        public async Task<IActionResult> RegenerateAllCrops(int mediaId)
        {
            var media = mediaService.GetById(mediaId);
            if (media == null)
            {
                return NotFound();
            }

            try
            {
                // Generate all crops immediately
                await cropProcessor.ProcessMediaCropsAsync(mediaId);

                var urls = cropUrlBuilder.BuildAllCropUrls(media);

                return Ok(new { success = true, urls });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }



        /// <summary>
        /// Regenerate all media items (queue all images that don't have pending/processing entries)
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/RegenerateAllMedia
        /// </remarks>
        [HttpPost]
        public IActionResult RegenerateAllMedia()
        {
            return QueueAllMedia(null);
        }

        /// <summary>
        /// Regenerate only a specific set of crop aliases across all media items.
        /// When the posted list is empty or null, behaves as a full regeneration.
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/RegenerateAllMediaWithCrops
        /// </remarks>
        [HttpPost]
        public IActionResult RegenerateAllMediaWithCrops([FromBody] RegenerateCropsRequest? request)
        {
            // Sanitize: trim, drop whitespace, de-duplicate (case-insensitive).
            var sanitized = (request?.Aliases ?? Array.Empty<string>())
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (sanitized.Length == 0)
            {
                return BadRequest(new { success = false, error = "At least one crop alias is required. Use RegenerateAllMedia for a full regeneration." });
            }

            // Resolve against configured crops case-insensitively and canonicalize to the configured casing.
            // Each token is either "Alias" or "Alias:WxH".
            var aliasCanonical = settings.Crops
                .ToDictionary(g => g.Alias, g => g.Alias, StringComparer.OrdinalIgnoreCase);

            var sizedCanonical = settings.EnumerateCrops()
                .ToDictionary(
                    c => $"{c.Alias}:{c.Width}x{c.Height}",
                    c => $"{c.Alias}:{c.Width}x{c.Height}",
                    StringComparer.OrdinalIgnoreCase);

            var canonical = new List<string>(sanitized.Length);
            var unknown = new List<string>();

            foreach (var token in sanitized)
            {
                var colon = token.IndexOf(':');
                if (colon < 0)
                {
                    if (aliasCanonical.TryGetValue(token, out var canon))
                        canonical.Add(canon);
                    else
                        unknown.Add(token);
                }
                else
                {
                    if (sizedCanonical.TryGetValue(token, out var canon))
                        canonical.Add(canon);
                    else
                        unknown.Add(token);
                }
            }

            if (unknown.Count > 0)
            {
                return BadRequest(new { success = false, error = $"Unknown crop selection(s): {string.Join(", ", unknown)}" });
            }

            return QueueAllMedia(canonical.ToArray());
        }

        /// <summary>
        /// Returns the list of configured crop aliases, each with the number of dimension variants.
        /// </summary>
        /// <remarks>
        /// Endpoint: /Umbraco/backoffice/PhImageCrops/ImageCropsApi/GetCropAliases
        /// </remarks>
        [HttpGet]
        public IActionResult GetCropAliases()
        {
            var groups = settings.Crops
                .OrderBy(g => g.Alias, StringComparer.OrdinalIgnoreCase)
                .Select(g => new
                {
                    alias = g.Alias,
                    count = g.Sizes.Count,
                    dimensions = g.Sizes.OrderByDescending(s => s.Width)
                                  .Select(s => new { width = s.Width, height = s.Height })
                                  .ToArray()
                })
                .ToArray();

            return Ok(groups);
        }

        /// <summary>
        /// Queue all image media for regeneration. Caller is responsible for validating/sanitizing aliases.
        /// </summary>
        /// <param name="aliases">Null or empty = full regen; non-empty = scoped regen of the given crop aliases.</param>
        private IActionResult QueueAllMedia(string[]? aliases)
        {
            try
            {
                var allMedia = mediaService.GetPagedDescendants(-1, 0, int.MaxValue, out long _)
                    .Where(m => m.ContentType.Alias == "Image" && !m.Trashed)
                    .ToList();

                int queuedCount = 0;
                int skippedCount = 0;

                var hasScope = aliases != null && aliases.Length > 0;

                foreach (var media in allMedia)
                {
                    var existingItem = queueRepository.GetByMediaId(media.Id);

                    // Skip Processing items only — those are actively being worked on by the background service
                    // and resetting their state would clobber in-flight work. Pending items are safe to re-enqueue;
                    // Enqueue's merge logic handles scope upgrades (e.g. scoped → full pass).
                    if (existingItem != null && existingItem.Status == "Processing")
                    {
                        skippedCount++;
                        continue;
                    }

                    queueRepository.Enqueue(media.Id, media.Key, hasScope ? aliases : null);
                    queuedCount++;
                }

                return Ok(new
                {
                    success = true,
                    queuedCount,
                    skippedCount,
                    totalImages = allMedia.Count,
                    scoped = hasScope,
                    aliases = hasScope ? aliases : null
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Parse comma-separated alias list, returning null for null/empty strings.
        /// </summary>
        private static string[]? ParseAliasList(string? commaSeparated)
        {
            if (string.IsNullOrWhiteSpace(commaSeparated))
            {
                return null;
            }

            var parts = commaSeparated
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            return parts.Length == 0 ? null : parts;
        }

        public sealed class RegenerateCropsRequest
        {
            public string[]? Aliases { get; set; }
        }

        /// <summary>
        /// Calculate hash for change detection (includes focal point and user-defined crop coordinates)
        /// </summary>
        private static string? CalculateFocalPointHash(object? umbracoFileValue)
        {
            try
            {
                if (umbracoFileValue == null)
                {
                    return null;
                }

                var json = umbracoFileValue.ToString();
                if (string.IsNullOrEmpty(json))
                {
                    return null;
                }

                var jObject = JObject.Parse(json);
                var focalX = jObject["focalPoint"]?["left"]?.Value<decimal>() ?? 0.5m;
                var focalY = jObject["focalPoint"]?["top"]?.Value<decimal>() ?? 0.5m;

                // Start with focal point (using F4 to match MediaSavedNotificationHandler)
                var hashInput = $"{focalX:F4},{focalY:F4}";

                // Also include user-defined crop coordinates (sorted by alias for consistency)
                if (jObject["crops"] is JArray crops)
                {
                    var sortedCrops = crops
                        .Where(c => c["coordinates"] != null)
                        .OrderBy(c => c["alias"]?.Value<string>() ?? "");

                    foreach (var crop in sortedCrops)
                    {
                        var alias = crop["alias"]?.Value<string>();
                        var coords = crop["coordinates"];
                        if (coords != null && !string.IsNullOrEmpty(alias))
                        {
                            var x1 = coords["x1"]?.Value<decimal>() ?? 0;
                            var y1 = coords["y1"]?.Value<decimal>() ?? 0;
                            var x2 = coords["x2"]?.Value<decimal>() ?? 0;
                            var y2 = coords["y2"]?.Value<decimal>() ?? 0;
                            hashInput += $"|{alias}:{x1:F4},{y1:F4},{x2:F4},{y2:F4}";
                        }
                    }
                }
                var hashBytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(hashInput));
                return BitConverter.ToString(hashBytes).Replace("-", "");
            }
            catch
            {
                return null;
            }
        }
    }
}
