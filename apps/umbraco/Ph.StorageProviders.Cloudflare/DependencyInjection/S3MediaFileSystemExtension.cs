using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.StorageProviders.Cloudflare.IO;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Infrastructure.DependencyInjection;

namespace Ph.StorageProviders.Cloudflare.DependencyInjection
{
    public static class S3MediaFileSystemExtension
    {
        public static IUmbracoBuilder AddS3MediaFileSystemWithImageSharpCache(this IUmbracoBuilder builder)
            => builder.AddS3MediaFileSystem()
                      .AddS3ImageSharpCache();

        public static IUmbracoBuilder AddS3MediaFileSystem(this IUmbracoBuilder builder)
            => builder.AddInternal();

        internal static IUmbracoBuilder AddInternal(this IUmbracoBuilder builder, Action<OptionsBuilder<CloudflareStorageProviderConfig>>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Services.TryAddSingleton<IS3FileSystemProvider, S3FileSystemProvider>();

            // Registers the config
            builder.Services.Configure<CloudflareStorageProviderConfig>(builder.Config.GetPhSection(CloudflareStorageProviderConfig.ConfigSectionName));

            builder.SetMediaFileSystem(provider => provider.GetRequiredService<IS3FileSystemProvider>().GetFileSystem(CloudflareStorageProviderConfig.MediaFileSystemName));

            builder.MediaUrlProviders().Insert<CdnMediaUrlProvider>();

            // Configure CDN as allowed media host
            builder.Services.AddOptions<ContentSettings>().PostConfigure<IOptions<CloudflareStorageProviderConfig>>((options, cdnMediaUrlProviderOptions) =>
            {
                string cdnMediaHost = cdnMediaUrlProviderOptions.Value.CdnUrl.Host;
                if (!options.AllowedMediaHosts.Contains(cdnMediaHost, StringComparer.OrdinalIgnoreCase))
                {
                    options.AllowedMediaHosts = [.. options.AllowedMediaHosts, cdnMediaHost];
                }
            });

            return builder;
        }
    }
}
