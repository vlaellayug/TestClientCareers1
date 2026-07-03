using System.Reflection;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.ContentApi.Contracts.Models;
using Ph.ImageCrops.Configuration;
using Ph.ImageCrops.Services;
using Ph.StorageProviders.Cloudflare;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.PublishedCache;

namespace Ph.ContentApi.Processing.Processors
{
    /// <summary>
    /// Processes RichTextValue objects and rewrites embedded image sources to their WebP equivalents.
    /// </summary>
    public class RichTextValueProcessor : BaseValueProcessor
    {
        private const string WrapperId = "rte-webp-wrapper";
        private const string MediaPathPrefix = "media/";

        private readonly ICropUrlBuilder cropUrlBuilder;
        private readonly IOptions<ImageCropConfig> imageCropConfig;
        private readonly IOptions<CloudflareStorageProviderConfig> storageConfig;
        private readonly IOptions<ContentSettings> contentSettings;
        private readonly IPublishedSnapshotAccessor publishedSnapshotAccessor;
        private readonly ILogger<RichTextValueProcessor> logger;

        public RichTextValueProcessor(
            ICropUrlBuilder cropUrlBuilder,
            IOptions<ImageCropConfig> imageCropConfig,
            IOptions<CloudflareStorageProviderConfig> storageConfig,
            IOptions<ContentSettings> contentSettings,
            IPublishedSnapshotAccessor publishedSnapshotAccessor,
            ILogger<RichTextValueProcessor> logger)
        {
            this.cropUrlBuilder = cropUrlBuilder;
            this.imageCropConfig = imageCropConfig;
            this.storageConfig = storageConfig;
            this.contentSettings = contentSettings;
            this.publishedSnapshotAccessor = publishedSnapshotAccessor;
            this.logger = logger;
        }

        /// <summary>
        /// Determines if this processor can handle RichTextValue types.
        /// </summary>
        /// <param name="value">The value to check (used for type inspection)</param>
        /// <param name="valueType">The type to evaluate for compatibility</param>
        /// <returns>True if the type is RichTextValue</returns>
        protected override bool CanHandleSingleValue(object value, Type valueType)
        {
            return typeof(RichTextValue).IsAssignableFrom(valueType);
        }

        /// <summary>
        /// Asynchronously processes a single RichTextValue object, rewriting internal image sources to WebP URLs.
        /// </summary>
        /// <param name="value">The RichTextValue object to process</param>
        /// <param name="context">The processing context (unused)</param>
        /// <param name="propertyInfo">Optional property information (unused)</param>
        /// <returns>The RichTextValue object with WebP-rewritten markup</returns>
        protected override Task<object?> ProcessSingleValueAsync(object value, IValueProcessorContext context, PropertyInfo? propertyInfo)
        {
            if (value is not RichTextValue richText)
            {
                return Task.FromResult<object?>(null);
            }

            if (!string.IsNullOrWhiteSpace(richText.Markup))
            {
                richText.Markup = RewriteImageSourcesToWebP(richText.Markup);
            }

            return Task.FromResult<object?>(richText);
        }

        /// <summary>
        /// Rewrites the src attribute of each internal img tag to point to the original WebP rendition.
        /// Resolution strategy: first try the data-udi attribute (authoritative); if absent or
        /// unresolvable, fall back to parsing the src URL against the configured CDN host.
        /// External images are left untouched.
        /// </summary>
        private string RewriteImageSourcesToWebP(string markup)
        {
            try
            {
                var doc = new HtmlDocument { OptionWriteEmptyNodes = true };

                // Wrap in a dummy root so HAP treats the fragment as a proper tree
                // and matches images nested inside figure/picture/etc.
                var wrapped = $"<div id='{WrapperId}'>{markup}</div>";
                doc.LoadHtml(wrapped);

                var imageNodes = doc.DocumentNode.Descendants("img").ToList();
                if (imageNodes.Count == 0)
                {
                    return markup;
                }

                var modified = false;

                foreach (var img in imageNodes)
                {
                    var (mediaFolderPath, originalFileName) = ResolveMediaPath(img);
                    if (string.IsNullOrEmpty(mediaFolderPath) || string.IsNullOrEmpty(originalFileName))
                    {
                        continue;
                    }

                    var webpUrl = this.cropUrlBuilder.BuildOriginalWebPUrl(
                        mediaFolderPath,
                        originalFileName,
                        this.imageCropConfig.Value.Quality);

                    if (string.IsNullOrEmpty(webpUrl))
                    {
                        continue;
                    }

                    img.SetAttributeValue("src", webpUrl);
                    modified = true;
                }

                if (!modified)
                {
                    return markup;
                }

                var rootNode = doc.GetElementbyId(WrapperId);
                return rootNode?.InnerHtml ?? markup;
            }
            catch (Exception ex)
            {
                this.logger.LogWarning(ex, "Failed to rewrite rich text image sources to WebP; returning original markup.");
                return markup;
            }
        }

        /// <summary>
        /// Resolves the media folder path and original filename for an img node, preferring
        /// data-udi resolution over URL parsing.
        /// </summary>
        private (string? folder, string? fileName) ResolveMediaPath(HtmlNode img)
        {
            var udiValue = img.GetAttributeValue("data-udi", string.Empty);
            var (folder, fileName) = ResolveFromUdi(udiValue);

            if (!string.IsNullOrEmpty(folder) && !string.IsNullOrEmpty(fileName))
            {
                return (folder, fileName);
            }

            var src = img.GetAttributeValue("src", string.Empty);
            return ResolveFromUrl(src);
        }

        /// <summary>
        /// Attempts to resolve a media reference via its UDI using the published media cache.
        /// </summary>
        private (string? folder, string? fileName) ResolveFromUdi(string udiValue)
        {
            if (string.IsNullOrWhiteSpace(udiValue))
            {
                return (null, null);
            }

            if (!UdiParser.TryParse(udiValue, out var udi)
                || udi is not GuidUdi guidUdi
                || guidUdi.EntityType != Constants.UdiEntityType.Media)
            {
                return (null, null);
            }

            if (!this.publishedSnapshotAccessor.TryGetPublishedSnapshot(out var snapshot) || snapshot?.Media == null)
            {
                return (null, null);
            }

            var media = snapshot.Media.GetById(guidUdi.Guid);
            if (media == null)
            {
                return (null, null);
            }

            var umbracoFile = media.Value("umbracoFile");
            return (CropUrlBuilder.ExtractMediaFolderPath(umbracoFile), CropUrlBuilder.ExtractOriginalFileName(umbracoFile));
        }

        /// <summary>
        /// Attempts to resolve a media reference by parsing the src URL. Only rewrites URLs hosted
        /// on the configured CDN (for absolute URLs) or relative URLs starting with /media/.
        /// Files that don't look like images are rejected so non-image media (PDFs, videos) are left alone.
        /// </summary>
        private (string? folder, string? fileName) ResolveFromUrl(string src)
        {
            if (string.IsNullOrWhiteSpace(src))
            {
                return (null, null);
            }

            string path;

            if (Uri.TryCreate(src, UriKind.Absolute, out var absoluteUri))
            {
                var cdnHost = this.storageConfig.Value.CdnUrl?.Host;
                if (string.IsNullOrEmpty(cdnHost)
                    || !string.Equals(absoluteUri.Host, cdnHost, StringComparison.OrdinalIgnoreCase))
                {
                    return (null, null);
                }

                path = absoluteUri.AbsolutePath;
            }
            else if (src.StartsWith('/'))
            {
                path = src;
            }
            else
            {
                return (null, null);
            }

            var (folder, fileName) = CropUrlBuilder.SplitMediaSrc(path);
            if (string.IsNullOrEmpty(folder) || string.IsNullOrEmpty(fileName))
            {
                return (null, null);
            }

            if (!folder.StartsWith(MediaPathPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return (null, null);
            }

            if (!IsImageFile(fileName))
            {
                return (null, null);
            }

            return (folder, fileName);
        }

        /// <summary>
        /// Checks whether the filename has an extension Umbraco considers an image,
        /// using the configured <c>ContentSettings:Imaging:ImageFileTypes</c> list.
        /// </summary>
        private bool IsImageFile(string fileName)
        {
            var ext = Path.GetExtension(fileName);
            if (string.IsNullOrEmpty(ext))
            {
                return false;
            }

            // ImageFileTypes entries are stored without the leading dot.
            var extWithoutDot = ext[1..];
            return this.contentSettings.Value.Imaging?.ImageFileTypes?
                .Any(t => string.Equals(t, extWithoutDot, StringComparison.OrdinalIgnoreCase)) ?? false;
        }
    }
}
