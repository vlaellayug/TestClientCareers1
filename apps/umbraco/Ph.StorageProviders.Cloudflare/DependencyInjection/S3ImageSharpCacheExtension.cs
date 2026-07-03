using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ph.StorageProviders.Cloudflare.ImageSharp;
using SixLabors.ImageSharp.Web.Caching;

namespace Ph.StorageProviders.Cloudflare.DependencyInjection
{
    public static class S3ImageSharpCacheExtension
    {

        private const string _cachePath = "cache";

        public static IUmbracoBuilder AddS3ImageSharpCache(this IUmbracoBuilder builder)
                => builder.AddInternal(CloudflareStorageProviderConfig.MediaFileSystemName, _cachePath);

        internal static IUmbracoBuilder AddInternal(this IUmbracoBuilder builder, string mediaFileSystemName, string cachePath)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Services.AddUnique<IImageCache>(provider => new S3FileSystemImageCache(
                provider.GetRequiredService<IOptions<CloudflareStorageProviderConfig>>(), mediaFileSystemName, cachePath));

            return builder;
        }
    }
}
