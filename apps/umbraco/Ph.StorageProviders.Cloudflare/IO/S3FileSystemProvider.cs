using System.Collections.Concurrent;
using Amazon.S3;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Hosting;
using Umbraco.Cms.Core.IO;

namespace Ph.StorageProviders.Cloudflare.IO
{
    public sealed class S3FileSystemProvider : IS3FileSystemProvider
    {
        private readonly ConcurrentDictionary<string, IS3FileSystem> _fileSystems = new();
        private readonly IOptions<CloudflareStorageProviderConfig> cloudflareStorageOptions;
        private readonly IOptions<GlobalSettings> globalSettingsOptions;
        private readonly IHostingEnvironment hostingEnvironment;
        private readonly IIOHelper ioHelper;
        private readonly FileExtensionContentTypeProvider _fileExtensionContentTypeProvider;

        public S3FileSystemProvider(
            IOptions<CloudflareStorageProviderConfig> cloudflareStorageOptions,
            IOptions<GlobalSettings> globalSettingsOptions,
            IHostingEnvironment hostingEnvironment,
            IIOHelper ioHelper)
        {
            this.cloudflareStorageOptions = cloudflareStorageOptions ?? throw new ArgumentNullException(nameof(cloudflareStorageOptions));
            this.globalSettingsOptions = globalSettingsOptions;
            this.hostingEnvironment = hostingEnvironment;
            this.ioHelper = ioHelper;
            _fileExtensionContentTypeProvider = new FileExtensionContentTypeProvider();
        }

        public IS3FileSystem GetFileSystem(string name)
        {
            return _fileSystems.GetOrAdd(name, name =>
            {
                CloudflareStorageProviderConfig options = cloudflareStorageOptions.Value;

                var clientConfig = new AmazonS3Config
                {
                    AuthenticationRegion = options.Region,
                    ServiceURL = options.ServiceUrl,
                    ForcePathStyle = true
                };

                var s3Client = new AmazonS3Client(
                    options.AccessKey,
                    options.SecretKey,
                    clientConfig);

                return new S3FileSystem(options, this.globalSettingsOptions.Value, this.hostingEnvironment, this.ioHelper, _fileExtensionContentTypeProvider, s3Client);
            });
        }
    }
}