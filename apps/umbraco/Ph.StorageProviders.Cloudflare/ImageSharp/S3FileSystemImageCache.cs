using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp.Web;
using SixLabors.ImageSharp.Web.Caching;
using SixLabors.ImageSharp.Web.Caching.AWS;
using SixLabors.ImageSharp.Web.Resolvers;

namespace Ph.StorageProviders.Cloudflare.ImageSharp
{
    public sealed class S3FileSystemImageCache : IImageCache
    {
        private readonly string cachePath;
        private readonly AWSS3StorageCache baseCache;
        private readonly IAmazonS3 s3Client;
        private readonly string bucketName;
        private readonly string cacheFolder;
        
        public S3FileSystemImageCache(IOptions<CloudflareStorageProviderConfig> options, string mediaFileSystemName, string cachePath)
        {
            this.cachePath = cachePath;

            this.bucketName = options.Value.BucketName;

            AWSS3StorageCacheOptions cacheOptions = GetAWSS3StorageCacheOptions(options.Value);

            baseCache = new AWSS3StorageCache(Options.Create(cacheOptions));
            
            s3Client = AmazonS3ClientFactory.CreateClient(cacheOptions);
            this.cacheFolder = string.IsNullOrEmpty(cacheOptions.CacheFolder)
                ? string.Empty
                : cacheOptions.CacheFolder.Trim().Trim('/') + '/';
        }

        private static AWSS3StorageCacheOptions GetAWSS3StorageCacheOptions(CloudflareStorageProviderConfig s3FileSystemOptions)
        {
            AWSS3StorageCacheOptions cacheOptions = new()
            {
                BucketName = s3FileSystemOptions.BucketName,
                Region = s3FileSystemOptions.Region,
                AccessKey = s3FileSystemOptions.AccessKey,
                AccessSecret = s3FileSystemOptions.SecretKey,
                Endpoint = s3FileSystemOptions.ServiceUrl
            };

            return cacheOptions;
        }

        public async Task<IImageCacheResolver?> GetAsync(string key)
        {
            string cacheAndKey = $"{cachePath}/{key}";

            return await baseCache.GetAsync(cacheAndKey);
        }


        
        public Task SetAsync(string key, Stream stream, ImageCacheMetadata metadata)
        {
            string cacheAndKey = $"{cachePath}/{key}";

            PutObjectRequest request = new()
            {
                BucketName = this.bucketName,
                Key = this.GetKeyWithFolder(cacheAndKey),
                ContentType = metadata.ContentType,
                InputStream = stream,
                AutoCloseStream = false,
                DisablePayloadSigning = true
            };

            foreach (KeyValuePair<string, string> d in metadata.ToDictionary())
            {
                request.Metadata.Add(d.Key, d.Value);
            }

            return this.s3Client.PutObjectAsync(request);
        }

        private string GetKeyWithFolder(string key)
            => this.cacheFolder + key;
    }
}
