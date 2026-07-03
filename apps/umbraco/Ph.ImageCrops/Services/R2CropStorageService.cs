using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.ImageCrops.Configuration;
using Ph.StorageProviders.Cloudflare;

namespace Ph.ImageCrops.Services
{
    /// <summary>
    /// Service for uploading and deleting crops and original WebP versions to/from R2
    /// </summary>
    public interface IR2CropStorageService
    {
        /// <summary>
        /// Upload a crop to R2
        /// </summary>
        /// <param name="mediaFolderPath">The folder path where the original image is stored (e.g., "media/0rek0mq5")</param>
        /// <param name="crop">Crop definition</param>
        /// <param name="imageData">WebP image bytes</param>
        /// <param name="purgeCache">Whether to purge the CDN cache immediately (default: true). Set to false when batching multiple uploads.</param>
        /// <returns>The CDN URL of the uploaded crop (for batched cache purging)</returns>
        Task<string?> UploadCropAsync(string mediaFolderPath, CropDefinition crop, byte[] imageData, bool purgeCache = true);

        /// <summary>
        /// Upload original WebP version to R2
        /// </summary>
        /// <param name="mediaFolderPath">The folder path where the original image is stored (e.g., "media/0rek0mq5")</param>
        /// <param name="originalFileName">The original filename (e.g., "corporate-header.png")</param>
        /// <param name="imageData">WebP image bytes</param>
        /// <param name="quality">Image quality</param>
        /// <param name="purgeCache">Whether to purge the CDN cache immediately (default: true). Set to false when batching multiple uploads.</param>
        /// <returns>The CDN URL of the uploaded WebP (for batched cache purging)</returns>
        Task<string?> UploadOriginalWebPAsync(string mediaFolderPath, string originalFileName, byte[] imageData, int quality, bool purgeCache = true);

        /// <summary>
        /// Delete all crops and original WebP for a media item
        /// </summary>
        /// <param name="mediaFolderPath">The folder path where crops are stored</param>
        /// <param name="originalFileName">The original filename for deleting the WebP version</param>
        Task DeleteAllCropsAsync(string mediaFolderPath, string? originalFileName = null);
    }

    public class R2CropStorageService : IR2CropStorageService
    {
        private readonly AmazonS3Client s3Client;
        private readonly CloudflareStorageProviderConfig storageConfig;
        private readonly ImageCropConfig cropSettings;
        private readonly ILogger<R2CropStorageService> logger;
        private readonly ICropUrlBuilder cropUrlBuilder;
        private readonly ICloudflareCachePurgeService cachePurgeService;

        public R2CropStorageService(
            IOptions<CloudflareStorageProviderConfig> storageConfig,
            IOptions<ImageCropConfig> cropSettings,
            ILogger<R2CropStorageService> logger,
            ICropUrlBuilder cropUrlBuilder,
            ICloudflareCachePurgeService cachePurgeService)
        {
            this.storageConfig = storageConfig.Value;
            this.cropSettings = cropSettings.Value;
            this.logger = logger;
            this.cropUrlBuilder = cropUrlBuilder;
            this.cachePurgeService = cachePurgeService;

            // Create S3 client using existing Cloudflare config
            var clientConfig = new AmazonS3Config
            {
                AuthenticationRegion = this.storageConfig.Region,
                ServiceURL = this.storageConfig.ServiceUrl,
                ForcePathStyle = true
            };

            s3Client = new AmazonS3Client(this.storageConfig.AccessKey, this.storageConfig.SecretKey, clientConfig);
        }

        public async Task<string?> UploadCropAsync(string mediaFolderPath, CropDefinition crop, byte[] imageData, bool purgeCache = true)
        {
            var key = this.cropUrlBuilder.BuildCropKey(mediaFolderPath, crop, cropSettings.Quality);
            var cdnUrl = this.cropUrlBuilder.BuildCropUrl(mediaFolderPath, crop);

            try
            {
                using var stream = new MemoryStream(imageData);
                var request = new PutObjectRequest
                {
                    BucketName = storageConfig.BucketName,
                    Key = key,
                    ContentType = "image/webp",
                    InputStream = stream,
                    DisablePayloadSigning = true
                };

                await s3Client.PutObjectAsync(request);

                logger.LogDebug(
                    "Uploaded crop {CropAlias} to R2: {Key}",
                    crop.Alias, key);

                // Purge CDN cache for the uploaded crop (only if enabled and requested)
                if (purgeCache && cachePurgeService.IsEnabled)
                {
                    await cachePurgeService.PurgeUrlsAsync(new[] { cdnUrl });
                }

                return cdnUrl;
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Failed to upload crop {CropAlias} to R2: {Key}",
                    crop.Alias, key);
                throw;
            }
        }

        public async Task<string?> UploadOriginalWebPAsync(string mediaFolderPath, string originalFileName, byte[] imageData, int quality, bool purgeCache = true)
        {
            var key = this.cropUrlBuilder.BuildOriginalWebPKey(mediaFolderPath, originalFileName, quality);
            var cdnUrl = this.cropUrlBuilder.BuildOriginalWebPUrl(mediaFolderPath, originalFileName, quality);

            try
            {
                using var stream = new MemoryStream(imageData);
                var request = new PutObjectRequest
                {
                    BucketName = storageConfig.BucketName,
                    Key = key,
                    ContentType = "image/webp",
                    InputStream = stream,
                    DisablePayloadSigning = true
                };

                await s3Client.PutObjectAsync(request);

                logger.LogDebug(
                    "Uploaded original WebP to R2: {Key}",
                    key);

                // Purge CDN cache for the uploaded original WebP (only if enabled and requested)
                if (purgeCache && cachePurgeService.IsEnabled)
                {
                    await cachePurgeService.PurgeUrlsAsync(new[] { cdnUrl });
                }

                return cdnUrl;
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Failed to upload original WebP to R2: {Key}",
                    key);
                throw;
            }
        }

        public async Task DeleteAllCropsAsync(string mediaFolderPath, string? originalFileName = null)
        {
            try
            {
                // Build list of crop keys to delete
                var keysToDelete = cropSettings.EnumerateCrops()
                    .Select(crop => this.cropUrlBuilder.BuildCropKey(mediaFolderPath, crop, cropSettings.Quality))
                    .Select(key => new KeyVersion { Key = key })
                    .ToList();

                // Add original WebP key if filename is provided
                if (!string.IsNullOrEmpty(originalFileName))
                {
                    var originalWebPKey = this.cropUrlBuilder.BuildOriginalWebPKey(mediaFolderPath, originalFileName, cropSettings.Quality);
                    keysToDelete.Add(new KeyVersion { Key = originalWebPKey });
                }

                if (keysToDelete.Count == 0)
                {
                    return;
                }

                var deleteRequest = new DeleteObjectsRequest
                {
                    BucketName = storageConfig.BucketName,
                    Objects = keysToDelete
                };

                await s3Client.DeleteObjectsAsync(deleteRequest);

                logger.LogInformation(
                    "Deleted {Count} items (crops + original WebP) from R2 folder: {Folder}",
                    keysToDelete.Count, mediaFolderPath);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to delete crops from R2 folder: {Folder}", mediaFolderPath);
                throw;
            }
        }
    }
}
