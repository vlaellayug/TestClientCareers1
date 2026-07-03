using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Ph.ImageCrops.Configuration;
using Ph.StorageProviders.Cloudflare;
using Umbraco.Cms.Core.Models;

namespace Ph.ImageCrops.Services
{
    /// <summary>
    /// Builds deterministic URLs for generated crops and original WebP versions in R2
    /// </summary>
    public interface ICropUrlBuilder
    {
        /// <summary>
        /// Build the crop key
        /// </summary>
        /// <param name="mediaFolderPath">The folder path where the original image is stored (e.g., "media/0rek0mq5")</param>
        /// <param name="crop">Crop definition</param>
        /// <param name="quality">Image quality</param>
        /// <returns>Crop URL path without the domain</returns>
        string BuildCropKey(string mediaFolderPath, CropDefinition crop, int quality);

        /// <summary>
        /// Build the public URL for a crop
        /// </summary>
        /// <param name="mediaFolderPath">The folder path where the original image is stored (e.g., "media/0rek0mq5")</param>
        /// <param name="crop">Crop definition</param>
        /// <returns>Full public URL to the crop</returns>
        string BuildCropUrl(string mediaFolderPath, CropDefinition crop);

        /// <summary>
        /// Build URLs for all configured crops
        /// </summary>
        /// <param name="mediaFolderPath">The folder path where the original image is stored</param>
        /// <returns>Dictionary of crop alias to URL</returns>
        Dictionary<string, string> BuildAllCropUrls(string mediaFolderPath);

        /// <summary>
        /// Build the key for original WebP version
        /// </summary>
        /// <param name="mediaFolderPath">The folder path where the original image is stored (e.g., "media/0rek0mq5")</param>
        /// <param name="originalFileName">The original filename (e.g., "corporate-header.png")</param>
        /// <param name="quality">Image quality</param>
        /// <returns>Original WebP key without the domain</returns>
        string BuildOriginalWebPKey(string mediaFolderPath, string originalFileName, int quality);

        /// <summary>
        /// Build the public URL for original WebP version
        /// </summary>
        /// <param name="mediaFolderPath">The folder path where the original image is stored (e.g., "media/0rek0mq5")</param>
        /// <param name="originalFileName">The original filename (e.g., "corporate-header.png")</param>
        /// <param name="quality">Image quality</param>
        /// <returns>Full public URL to the original WebP</returns>
        string BuildOriginalWebPUrl(string mediaFolderPath, string originalFileName, int quality);


        /// <summary>
        /// Build the public URL for a crop
        /// </summary>
        /// <param name="media">The media</param>
        /// <param name="crop">Crop definition</param>
        /// <returns>Full public URL to the crop</returns>
        string BuildCropUrl(IMedia media, CropDefinition crop);


        /// <summary>
        /// Build URLs for all configured crops
        /// </summary>
        /// <param name="media">The media</param>
        /// <returns>Dictionary of crop alias to URL</returns>
        Dictionary<string, string> BuildAllCropUrls(IMedia media);

        /// <summary>
        /// Build the public URL for a crop
        /// </summary>
        /// <param name="media">The published media</param>
        /// <param name="crop">Crop definition</param>
        /// <returns>Full public URL to the crop</returns>
        string BuildCropUrl(MediaWithCrops media, CropDefinition crop);

        /// <summary>
        /// Build URLs for all configured crops
        /// </summary>
        /// <param name="media">The published media</param>
        /// <returns>Dictionary of crop alias to URL</returns>
        Dictionary<string, string> BuildAllCropUrls(MediaWithCrops media);
    }

    public class CropUrlBuilder : ICropUrlBuilder
    {
        private readonly ImageCropConfig settings;
        private readonly CloudflareStorageProviderConfig storageConfig;

        public CropUrlBuilder(
            IOptions<ImageCropConfig> settings,
            IOptions<CloudflareStorageProviderConfig> storageConfig)
        {
            this.settings = settings.Value;
            this.storageConfig = storageConfig.Value;
        }

        public string BuildCropKey(string mediaFolderPath, CropDefinition crop, int quality)
        {
            var alias = crop.Alias.ToLowerInvariant();
            var filename = $"{alias}_{crop.Width}x{crop.Height}_q{quality}.webp";
            var folder = mediaFolderPath.TrimStart('/').TrimEnd('/');

            return $"{folder}/{filename}";
        }

        public string BuildCropUrl(string mediaFolderPath, CropDefinition crop)
        {
            var cdnUrl = storageConfig.CdnUrl.ToString().TrimEnd('/');

            return $"{cdnUrl}/{BuildCropKey(mediaFolderPath, crop, settings.Quality)}";
        }

        public Dictionary<string, string> BuildAllCropUrls(string mediaFolderPath)
        {
            var urls = new Dictionary<string, string>();

            foreach (var crop in settings.EnumerateCrops())
            {
                urls[crop.Alias] = BuildCropUrl(mediaFolderPath, crop);
            }

            return urls;
        }

        public string BuildCropUrl(IMedia media, CropDefinition crop)
        {
            // Return the updated URLs
            var mediaFolderPath = ExtractMediaFolderPath(media.GetValue("umbracoFile"));

            if (!string.IsNullOrEmpty(mediaFolderPath)) return BuildCropUrl(mediaFolderPath, crop);

            return string.Empty;
        }

        public Dictionary<string, string> BuildAllCropUrls(IMedia media)
        {
            // Return the updated URLs
            var mediaFolderPath = ExtractMediaFolderPath(media.GetValue("umbracoFile"));

            if (!string.IsNullOrEmpty(mediaFolderPath)) return BuildAllCropUrls(mediaFolderPath);

            return [];
        }

        public Dictionary<string, string> BuildAllCropUrls(MediaWithCrops media)
        {
            // Return the updated URLs
            var mediaFolderPath = ExtractMediaFolderPath(media.Value("umbracoFile"));

            if (!string.IsNullOrEmpty(mediaFolderPath)) return BuildAllCropUrls(mediaFolderPath);

            return [];
        }

        public string BuildCropUrl(MediaWithCrops media, CropDefinition crop)
        {
            // Return the updated URLs
            var mediaFolderPath = ExtractMediaFolderPath(media.Value("umbracoFile"));

            if (!string.IsNullOrEmpty(mediaFolderPath)) return BuildCropUrl(mediaFolderPath, crop);

            return string.Empty;
        }

        public string BuildOriginalWebPKey(string mediaFolderPath, string originalFileName, int quality)
        {
            var baseFileName = Path.GetFileNameWithoutExtension(originalFileName);
            var filename = $"{baseFileName}_original_q{quality}.webp";
            var folder = mediaFolderPath.TrimStart('/').TrimEnd('/');

            return $"{folder}/{filename}";
        }

        public string BuildOriginalWebPUrl(string mediaFolderPath, string originalFileName, int quality)
        {
            var cdnUrl = storageConfig.CdnUrl.ToString().TrimEnd('/');

            return $"{cdnUrl}/{BuildOriginalWebPKey(mediaFolderPath, originalFileName, quality)}";
        }

        /// <summary>
        /// Append a cache-busting version token (<c>?v=</c>) to a media URL so the browser refetches
        /// when the media item changes. The token is the media's last-modified date, so the URL changes
        /// whenever the source image is replaced or its focal point / crop coordinates are edited
        /// (see issue #1104). The underlying R2 object keeps a stable key; only the query string varies.
        /// </summary>
        /// <param name="url">The media or crop URL to version</param>
        /// <param name="version">The media's last-modified date (e.g. UpdateDate)</param>
        /// <returns>The URL with a <c>v</c> query parameter, or the original URL if it was empty</returns>
        public static string AppendCacheBuster(string url, DateTime version)
        {
            if (string.IsNullOrEmpty(url))
            {
                return url;
            }

            var separator = url.Contains('?') ? '&' : '?';
            return $"{url}{separator}v={version.Ticks}";
        }

        /// <summary>
        /// Extract the media folder path from umbracoFile property
        /// </summary>
        public static string? ExtractMediaFolderPath(object? umbracoFileValue)
        {
            var (folder, _) = SplitMediaSrc(ExtractSrc(umbracoFileValue));
            return folder;
        }

        /// <summary>
        /// Extract the original filename from umbracoFile property
        /// </summary>
        public static string? ExtractOriginalFileName(object? umbracoFileValue)
        {
            var (_, fileName) = SplitMediaSrc(ExtractSrc(umbracoFileValue));
            return fileName;
        }

        /// <summary>
        /// Split a media src path (e.g. "/media/abc123/file.png" or
        /// "https://cdn.example/media/abc123/file.png") into the folder path ("media/abc123")
        /// and the original filename ("file.png"). Returns (null, null) if the path cannot be split.
        /// </summary>
        public static (string? folder, string? fileName) SplitMediaSrc(string? src)
        {
            if (string.IsNullOrEmpty(src))
            {
                return (null, null);
            }

            var lastSlashIndex = src.LastIndexOf('/');
            if (lastSlashIndex <= 0)
            {
                return (null, null);
            }

            var folder = src[..lastSlashIndex].TrimStart('/');
            var fileName = src[(lastSlashIndex + 1)..];

            if (string.IsNullOrEmpty(folder) || string.IsNullOrEmpty(fileName))
            {
                return (null, null);
            }

            return (folder, fileName);
        }

        /// <summary>
        /// Extracts the "src" field from the JSON value stored on the umbracoFile property.
        /// </summary>
        private static string? ExtractSrc(object? umbracoFileValue)
        {
            try
            {
                var json = umbracoFileValue?.ToString();
                if (string.IsNullOrEmpty(json))
                {
                    return null;
                }

                return JObject.Parse(json)["src"]?.Value<string>();
            }
            catch
            {
                return null;
            }
        }
    }
}
