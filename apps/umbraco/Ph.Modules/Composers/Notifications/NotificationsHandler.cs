using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Core;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Services;
using Ph.Cognition.Captioning;
using Ph.Cognition.Services;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;

namespace Ph.Modules.Composers.Notifications
{
    /// <summary>
    /// Settings and helper methods for notifications
    /// </summary>
    /// <remarks>
    /// Note: These need to be registered in DI to fire - see the AddCustomNotifications() method in <see cref="RegisterComposers()"/>
    ///
    /// See https://docs.umbraco.com/umbraco-cms/reference/notifications/
    /// </remarks>
    public static class NotificationSettings
    {
        internal static readonly string[] ImmortalAliases = ["siteSettings", "home", "jobBoard", "job", "pageNotFound", "widgetFolder", "themeSettings"]; // these can never be deleted!

        internal static readonly string[] HideOnCreateAliases = ["event"]; // these aliases are hidden from the navi menu by default

        public static bool ShouldNotBeDeleted(IContentBase node)
        {
            return ImmortalAliases.Contains(node.ContentType.Alias, StringComparer.OrdinalIgnoreCase) || (node.HasProperty(PhConstants.Content.DisableDelete) && node.GetValue<bool>(PhConstants.Content.DisableDelete));
        }

        public static bool ShouldVariantNotBeUnpublished(ContentItemDisplay content, ContentVariantDisplay variant)
        {
            // Check if the content is marked as "immortal" or has the "disable delete" property set
            var isImmortalOrDisableDelete = ImmortalAliases.Contains(content.ContentTypeAlias, StringComparer.OrdinalIgnoreCase) ||
                                            content
                                                .Variants?.FirstOrDefault()
                                                ?.Tabs?.FirstOrDefault(x => x.Alias == "meta/pageProperties")
                                                ?.Properties?.FirstOrDefault(x => x.Alias == PhConstants.Content.DisableDelete)
                                                ?.Value?.ToString() == "1";

            if (!isImmortalOrDisableDelete)
            {
                return false; // It's not immortal nor does it have the disable delete field set, variant can be unpublished
            }

            // Check if there are no variants or only one published variant
            bool hasSinglePublishedVariant = content.Variants == null ||
                                             content.Variants.Count(x => x.State == ContentSavedState.Published ||
                                                                            x.State == ContentSavedState.PublishedPendingChanges) <= 1;

            if (hasSinglePublishedVariant)
            {
                return true; // Cannot unpublish as there are no variants or only one published variant
            }

            // Check if the variant is the default or mandatory language
            if (variant?.Language?.IsDefault == true || variant?.Language?.IsMandatory == true)
            {
                return true; // Cannot unpublish as it is the default or mandatory language
            }

            return false; // Variant can be unpublished
        }
    }


    /// <summary>
    /// Disable Preview Link/Button for nodes which have no templateId, (which would normally cause a YSOD or 404)
    /// It will also disable the display of Links in the Info tab unless they are specified in the DisableLinksExceptFor array.
    /// </summary>
    public class OnDisablePreview : INotificationHandler<SendingContentNotification>
    {
        readonly IOptions<ContentConfig> config;
        private readonly IOptions<FrontendConfig> frontendConfig;
        private readonly IWebHostEnvironment webHostEnvironment;

        public OnDisablePreview(IOptions<ContentConfig> configOptions, IOptions<FrontendConfig> frontendConfig, IWebHostEnvironment webHostEnvironment)
        {
            config = configOptions;
            this.frontendConfig = frontendConfig;
            this.webHostEnvironment = webHostEnvironment;
        }

        public void Handle(SendingContentNotification notification)
        {
            var disablePreviewDocTypes = config.Value.DisablePreviewDocTypes;

            if (notification.Content.TemplateId == 0 || disablePreviewDocTypes.Contains(notification.Content.ContentTypeAlias, StringComparer.OrdinalIgnoreCase))
            {
                notification.Content.AllowPreview = false;

                if (notification.Content.ContentTypeAlias.InvariantEquals("jobXMLFeed"))
                {
                    // Add preview links for XML feed

                    if (notification.Content.Urls != null)
                    {
                        List<UrlInfo> urls = notification.Content.Urls.ToList();

                        foreach (UrlInfo url in urls.ToList())
                        {
                            var linkedInUrl = new UrlInfo(url.Text + "?format=linkedin", true, url.Culture);
                            var rssUrl = new UrlInfo(url.Text + "?format=rss", true, url.Culture);
                            var recruiticsUrl = new UrlInfo(url.Text + "?format=recruitics", true, url.Culture);
                            urls.Add(linkedInUrl);
                            urls.Add(recruiticsUrl);
                            urls.Add(rssUrl);
                        }

                        notification.Content.Urls = urls.ToArray();
                    }

                }
                else if (!config.Value.DisableLinksExceptFor.Contains(notification.Content.ContentTypeAlias, StringComparer.OrdinalIgnoreCase))
                {
                    notification.Content.Urls = null;
                }
            }

            // Process URLs: convert relative paths to absolute and replace domain for absolute URLs
            ProcessUrls(notification);
        }

        /// <summary>
        /// Processes URLs to convert relative paths to absolute and replace domains with UmbracoApplicationUrl
        /// </summary>
        private void ProcessUrls(SendingContentNotification notification)
        {
            // On localhost we leave URLs untouched so back-office links resolve to the local site
            // rather than the configured (e.g. UAT) frontend base URL.
            if (webHostEnvironment.IsDevelopment())
            {
                return;
            }

            if (notification.Content?.Urls == null || notification.Content.Urls.Length == 0)
            {
                return;
            }

            var baseUri = frontendConfig.Value.BaseUrl;

            var processedUrls = new List<UrlInfo>();

            foreach (var urlInfo in notification.Content.Urls)
            {
                var newUrl = UrlRewriteHelper.RewriteUrl(baseUri, urlInfo.Text);

                // Skip empty or invalid URLs
                if (newUrl == null)
                {
                    continue;
                }

                processedUrls.Add(new UrlInfo(newUrl, urlInfo.IsUrl, urlInfo.Culture));
            }

            // Remove duplicates by grouping by URL text and culture, taking the first of each group
            var distinctUrls = processedUrls
                .GroupBy(u => new { u.Text, u.Culture })
                .Select(g => g.First())
                .ToList();

            // Update the URLs collection (if empty, set to null to hide the Links section)
            notification.Content.Urls = distinctUrls.Count != 0 ? distinctUrls.ToArray() : null;
        }
    }

    /// <summary>
    /// Used to disable editing of the umbracoUrlName property on Job Board nodes for non-admin users.
    /// This prevents accidental changes to the URL slug which would break all job links.
    /// </summary>
    public class OnDisableJobBoardSlug : INotificationHandler<SendingContentNotification>
    {
        private readonly IBackOfficeSecurityAccessor backOfficeSecurityAccessor;

        public OnDisableJobBoardSlug(IBackOfficeSecurityAccessor backOfficeSecurityAccessor)
        {
            this.backOfficeSecurityAccessor = backOfficeSecurityAccessor;
        }

        public void Handle(SendingContentNotification notification)
        {
            // If current user is an admin user, do nothing

            if (backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser == null || backOfficeSecurityAccessor.BackOfficeSecurity.CurrentUser.IsAdmin())
            {
                return;
            }

            // Hide the umbracoUrlName property for Job Board nodes for non-admin users

            if (notification.Content.ContentTypeAlias.InvariantEquals("jobBoard"))
            {
                foreach (var variant in notification.Content.Variants)
                {
                    var umbracoUrlNameProperty = variant.Tabs.FirstOrDefault(x => x.Alias.InvariantEquals("meta/urlGeneration"))?.Properties?.FirstOrDefault(x => x.Alias == Constants.Conventions.Content.UrlName);

                    if (umbracoUrlNameProperty != null)
                    {
                        umbracoUrlNameProperty.Readonly = true; // make it read-only for non-admin users
                    }
                }   
            }
        }
    }

    /// <summary>
    /// Hides the Unpublish button for immortal nodes and nodes with the Disable Delete field set to true
    /// </summary>
    public class OnDisableUnpublishButton : INotificationHandler<SendingContentNotification>
    {
        public void Handle(SendingContentNotification notification)
        {
            const string unpublishPermissionCode = "Z"; // Refer to this link for the permission codes: https://docs.umbraco.com/umbraco-cms/extending/section-trees/trees/entity-actions#user-permission-codes

            int disabledUnpublishVariantCount = 0;

            foreach (var variant in notification.Content.Variants)
            {
                if (NotificationSettings.ShouldVariantNotBeUnpublished(notification.Content, variant))
                {
                    var allowedActions = variant.AllowedActions?.ToList() ?? [];

                    allowedActions.Remove(unpublishPermissionCode);

                    variant.AllowedActions = allowedActions;

                    disabledUnpublishVariantCount++;
                }
            }

            // Removes the unpublished button if all variants can't be unpublished
            if (disabledUnpublishVariantCount == notification.Content.Variants.Count())
            {
                var allowedActions = notification.Content.AllowedActions?.ToList() ?? [];

                allowedActions.Remove(unpublishPermissionCode);

                notification.Content.AllowedActions = allowedActions;
            }

        }
    }

    /// <summary>
    /// Rewrites media item links shown in the backoffice "Info" tab so they use the configured
    /// frontend base URL rather than exposing the internal/load-balanced host.
    /// </summary>
    /// <remarks>
    /// Mirrors the content URL rewriting performed by <see cref="OnDisablePreview"/> so that media
    /// links surfaced through the portal don't leak load-balanced URLs.
    /// </remarks>
    public class OnSendingMedia : INotificationHandler<SendingMediaNotification>
    {
        private readonly IOptions<FrontendConfig> frontendConfig;
        private readonly IWebHostEnvironment webHostEnvironment;

        public OnSendingMedia(IOptions<FrontendConfig> frontendConfig, IWebHostEnvironment webHostEnvironment)
        {
            this.frontendConfig = frontendConfig;
            this.webHostEnvironment = webHostEnvironment;
        }

        public void Handle(SendingMediaNotification notification)
        {
            // On localhost we leave the media link untouched so it resolves to the local site
            // rather than the configured (e.g. UAT) frontend base URL.
            if (webHostEnvironment.IsDevelopment())
            {
                return;
            }

            if (notification.Media?.MediaLink == null)
            {
                return;
            }

            var rewrittenUrl = UrlRewriteHelper.RewriteUrl(frontendConfig.Value.BaseUrl, notification.Media.MediaLink);

            if (rewrittenUrl != null)
            {
                notification.Media.MediaLink = rewrittenUrl;
            }
        }
    }

    /// <summary>
    /// Before content is published
    /// </summary>
    public class OnContentPublishing : INotificationHandler<ContentPublishingNotification>
    {
        public void Handle(ContentPublishingNotification notification)
        {
            foreach (var node in notification.PublishedEntities)
            {
                // Checks the event start date is before the end date

                if (node.ContentType.Alias.Equals("event", StringComparison.Ordinal))
                {
                    if (node.HasProperty("startDate") && node.HasProperty("endDate"))
                    {
                        var startDate = node.GetValue<DateTime>("startDate");

                        DateTime? endDate = node.GetValue("endDate") != null ? node.GetValue<DateTime>("endDate") : null;

                        if (endDate.HasValue && startDate > endDate)
                        {
                            notification.CancelOperation(new EventMessage("Error", $"The end date cannot be be before the start date for the event {node.Name}", EventMessageType.Error));
                        }
                    }
                }

                // If this is a Job Board node, ensure the umbracoUrlName property is set. Once set it won't be able to be edited by non-admin users. See OnDisableJobBoardSlug.

                if (node.ContentType.Alias.Equals("jobBoard", StringComparison.OrdinalIgnoreCase))
                {
                    if (node.CultureInfos != null && node.CultureInfos.Count > 0)
                    {
                        // when multilingual, we need to set for each culture

                        foreach (var culture in node.CultureInfos)
                        {
                            if (string.IsNullOrEmpty(node.GetValue<string>(Constants.Conventions.Content.UrlName, culture: culture.Culture)))
                            {
                                string? currentName = (node.GetPublishName(culture: culture.Culture) ?? node.GetCultureName(culture.Culture) ?? node.Name)?.ToLowerInvariant(); // get current name and lowercase it
                                node.SetValue(Constants.Conventions.Content.UrlName, currentName, culture: culture.Culture);
                            }
                        }
                    }
                    else // not multilingual
                    {
                        node.SetValue(Constants.Conventions.Content.UrlName, node.Name?.ToLowerInvariant());
                    }
                }
            }
        }
    }

    /// <summary>
    /// After content is published
    /// </summary>
    public class OnContentPublished : INotificationHandler<ContentPublishedNotification>
    {
        private readonly AppCaches appCaches;
        private readonly IWebHostEnvironment webHostEnvironment;

        public OnContentPublished(AppCaches appCaches, IWebHostEnvironment webHostEnvironment)
        {
            this.appCaches = appCaches;
            this.webHostEnvironment = webHostEnvironment;
        }

        public void Handle(ContentPublishedNotification notification)
        {
            // clear runtime cache for "Umbraco" keys

            appCaches.RuntimeCache.ClearByKey(CacheExtensions.UmbracoCacheKeyPrefix);

            // If the page is the XML feed clear the cache directory

            if (notification.PublishedEntities.Any(x => x.ContentType.Alias.InvariantEquals("jobXMLFeed")))
            {
                string feedDir = webHostEnvironment.MapPathPhDataRoot("XMLFeed");

                if (Directory.Exists(feedDir))
                {
                    try
                    {
                        Directory.Delete(feedDir, true);
                    }
                    catch { }
                }
            }

            foreach (var node in notification.PublishedEntities)
            {
                if (NotificationSettings.HideOnCreateAliases.Contains(node.ContentType.Alias, StringComparer.OrdinalIgnoreCase))
                {
                    node.SetValue(Umbraco.Cms.Core.Constants.Conventions.Content.NaviHide, true);
                }
            }
        }
    }

    /// <summary>
    /// Before content is deleted
    /// </summary>
    public class OnContentDeleting : INotificationHandler<ContentDeletingNotification>
    {
        public void Handle(ContentDeletingNotification notification)
        {
            foreach (var node in notification.DeletedEntities)
            {
                if (NotificationSettings.ShouldNotBeDeleted(node))
                {
                    notification.CancelOperation(NotificationMessage.NodeGetCannotBeRemovedMessage(node, "deleted"));
                }
            }
        }
    }

    /// <summary>
    /// Before content is unpublished
    /// </summary>
    public class OnContentUnpublishing : INotificationHandler<ContentUnpublishingNotification>
    {
        private readonly AppCaches appCaches;

        public OnContentUnpublishing(AppCaches appCaches)
        {
            this.appCaches = appCaches;
        }

        public void Handle(ContentUnpublishingNotification notification)
        {
            appCaches.RuntimeCache.ClearByKey(CacheExtensions.UmbracoCacheKeyPrefix);

            foreach (var node in notification.UnpublishedEntities)
            {
                if (NotificationSettings.ShouldNotBeDeleted(node))
                {
                    notification.CancelOperation(NotificationMessage.NodeGetCannotBeRemovedMessage(node, "unpublished"));
                }
            }
        }
    }

    /// <summary>
    /// When content is being sent to the bin
    /// </summary>
    public class OnContentRecycling : INotificationHandler<ContentMovingToRecycleBinNotification>
    {
        private readonly AppCaches appCaches;

        public OnContentRecycling(AppCaches appCaches)
        {
            this.appCaches = appCaches;
        }

        public void Handle(ContentMovingToRecycleBinNotification notification)
        {
            appCaches.RuntimeCache.ClearByKey(CacheExtensions.UmbracoCacheKeyPrefix);

            foreach (var item in notification.MoveInfoCollection)
            {
                var node = item.Entity;

                if (NotificationSettings.ShouldNotBeDeleted(node))
                {
                    notification.CancelOperation(NotificationMessage.NodeGetCannotBeRemovedMessage(node, "deleted"));
                }
            }
        }
    }

    /// <summary>
    /// Before media is deleted
    /// </summary>
    public class OnMediaDeleting : INotificationHandler<MediaDeletingNotification>
    {
        public void Handle(MediaDeletingNotification notification)
        {
            foreach (var node in notification.DeletedEntities)
            {
                if (NotificationSettings.ShouldNotBeDeleted(node))
                {
                    notification.CancelOperation(NotificationMessage.MediaCannotBeRemovedMessage(node, "deleted"));
                }
            }
        }
    }

    /// <summary>
    /// Before media is saved
    /// </summary>
    public class OnMediaSaving : INotificationHandler<MediaSavingNotification>
    {
        readonly IOptions<ContentConfig> config;
        private readonly ILogger<OnMediaSaving> logger;
        private readonly MediaClassifierService mediaClassifierService;
        private readonly MediaUrlGeneratorCollection mediaUrlGenerators;
        private readonly IOptions<ImagingConfig> imagingConfig;
        private readonly IOptions<MediaCaptioningConfig> mediaCaptioningConfig;
        private readonly Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment;
        private readonly IOptions<FeaturesConfig> features;

        public OnMediaSaving(IOptions<ContentConfig> configOptions, ILogger<OnMediaSaving> logger, MediaClassifierService mediaClassifierService, MediaUrlGeneratorCollection mediaUrlGenerators, IOptions<ImagingConfig> imagingConfig, IOptions<MediaCaptioningConfig> mediaCaptioningConfig, Umbraco.Cms.Core.Hosting.IHostingEnvironment hostingEnvironment, IOptions<FeaturesConfig> features)
        {
            config = configOptions;
            this.logger = logger;
            this.mediaClassifierService = mediaClassifierService;
            this.mediaUrlGenerators = mediaUrlGenerators;
            this.imagingConfig = imagingConfig;
            this.mediaCaptioningConfig = mediaCaptioningConfig;
            this.hostingEnvironment = hostingEnvironment;
            this.features = features;
        }

        public void Handle(MediaSavingNotification notification)
        {
            foreach (var media in notification.SavedEntities)
            {
                CheckMediaSize(notification, media);
                AddAltTextToMedia(media);
            }
        }

        private void AddAltTextToMedia(IMedia media)
        {
            if (!features.Value.MediaClassifier)
            {
                return;
            }

            if (!media.ContentType.Alias.InvariantEquals(Umbraco.Cms.Core.Constants.Conventions.MediaTypes.Image))
            {
                return;
            }

            if (!media.HasProperty(imagingConfig.Value.AltTextAlias))
            {
                return;
            }

            var url = media.GetUrl(Umbraco.Cms.Core.Constants.Conventions.Media.File, mediaUrlGenerators);

            if (string.IsNullOrEmpty(url))
            {
                return;
            }

            try
            {
                bool overideLink = imagingConfig.Value.EnableOverrideLink && !string.IsNullOrEmpty(imagingConfig.Value.OverrideLink);

                Uri baseUri = overideLink ? new Uri(imagingConfig.Value.OverrideLink ?? hostingEnvironment.ApplicationMainUrl.AbsoluteUri) : hostingEnvironment.ApplicationMainUrl;

                Uri mediaUrl = new Uri(baseUri, url);

                var timeout = TimeSpan.FromSeconds(Math.Max(1, mediaCaptioningConfig.Value.TimeoutSeconds));

                using (ExecutionContext.SuppressFlow())
                {
                    _ = Task.Run(async () =>
                    {
                        using var cts = new CancellationTokenSource(timeout);
                        var token = cts.Token;

                        try
                        {
                            await mediaClassifierService.ClassifyImage(mediaUrl, media, save: true, cancellationToken: token);
                        }
                        catch (OperationCanceledException)
                        {
                            logger.LogWarning("Alt text generation timed out for image {id}: {name}", media.Id, media.Name);
                        }
                        catch (Exception taskEx)
                        {
                            logger.LogError(taskEx, "Error in background Alt Text task for image {id}: {name}", media.Id, media.Name);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                // This catch block will only handle errors from *starting* the task (e.g., creating the Uri)
                logger.LogError(ex, "Error starting Alt Text task for {id}: {name}", media.Id, media.Name);
            }
        }

        private void CheckMediaSize(MediaSavingNotification notification, IMedia media)
        {
            var maxBytes = config.Value.MaxMediaFileSizeInBytes;
            var bytes = media.GetSizeInBytes();

            if (bytes > maxBytes)
            {
                var readableSize = FileHelper.GetHumanReadableFileSize(maxBytes);
                var reduction = FileHelper.GetHumanReadableFileSize(bytes - maxBytes);
                notification.CancelOperation(new EventMessage("Error", $"The file {media.Name} is over {readableSize} in size, which is too large. Please reduce it by {reduction} and try again.", EventMessageType.Error));
                logger.LogWarning("The file {fileName} was prevented from being saved to the Media section as it was over the maximum permitted size of {maxBytes} bytes ({MB}). You can increase this limit in PhCreative:Content:MaxMediaFileSizeInBytes field in appSettings.json", media.Name, maxBytes, readableSize);
            }
        }
    }

    public class OnMediaRecycling : INotificationHandler<MediaMovingToRecycleBinNotification>
    {
        public void Handle(MediaMovingToRecycleBinNotification notification)
        {
            foreach (var item in notification.MoveInfoCollection)
            {
                var node = item.Entity;

                if (NotificationSettings.ShouldNotBeDeleted(node))
                {
                    notification.CancelOperation(NotificationMessage.MediaCannotBeRemovedMessage(node, "deleted"));
                }
            }
        }
    }

    /// <summary>
    /// Before content is saved
    /// </summary>
    public class OnContentSaving : INotificationHandler<ContentSavingNotification>
    {
        private readonly IOptions<ContentConfig> contentConfig;
        private readonly IUmbracoContextAccessor umbracoContextAccessor;
        private readonly ILogger<OnContentSaving> logger;

        public OnContentSaving(IOptions<ContentConfig> contentConfigOptions, IUmbracoContextAccessor umbracoContextAccessor, ILogger<OnContentSaving> logger)
        {
            contentConfig = contentConfigOptions;
            this.umbracoContextAccessor = umbracoContextAccessor;
            this.logger = logger;
        }

        public void Handle(ContentSavingNotification notification)
        {
            foreach (var node in notification.SavedEntities)
            {
                ContentHelper.GenerateSummary(node, contentConfig, umbracoContextAccessor, logger);

                if (NotificationSettings.HideOnCreateAliases.Contains(node.ContentType.Alias, StringComparer.OrdinalIgnoreCase))
                {
                    node.SetValue(Umbraco.Cms.Core.Constants.Conventions.Content.NaviHide, true);
                }
            }
        }
    }

    /// <summary>
    /// Clears default language cache when language saved
    /// </summary>
    public class LanguageCacheRefresher : INotificationHandler<LanguageSavedNotification>, INotificationHandler<LanguageDeletedNotification>
    {
        private readonly IDefaultLanguageService defaultLanguageService;

        public LanguageCacheRefresher(IDefaultLanguageService defaultLanguageService)
        {
            this.defaultLanguageService = defaultLanguageService;
        }

        public void Handle(LanguageSavedNotification notification) => defaultLanguageService.ClearCache();
        public void Handle(LanguageDeletedNotification notification) => defaultLanguageService.ClearCache();
    }

    public static class NotificationMessage
    {
        public static EventMessage NodeGetCannotBeRemovedMessage(IContent node, string action)
        {
            return new EventMessage("Warning", $"The page '{node.Name}' has been set so it cannot be {action}. If you *really* wish to remove it then un-tick the Disable Delete checkbox within the Meta > Page Properties panel. Note that some key pages can never be removed.", EventMessageType.Error);
        }

        public static EventMessage MediaCannotBeRemovedMessage(IMedia node, string action)
        {
            return new EventMessage("Warning", $"The folder '{node.Name}' ({node.Id}) has been set so it cannot be {action}. If you *really* wish to unpublish it then un-tick the Disable Delete checkbox within the Content > Settings panel.", EventMessageType.Error);
        }
    }

    /// <summary>
    /// Shared logic for rewriting backoffice URLs onto the configured frontend base URL,
    /// used by both content (<see cref="OnDisablePreview"/>) and media (<see cref="OnSendingMedia"/>) handlers.
    /// </summary>
    public static class UrlRewriteHelper
    {
        /// <summary>
        /// Rewrites a URL so it uses the supplied base URL's scheme and host. Relative URLs are made
        /// absolute against the base; absolute URLs keep their path and query but adopt the base's
        /// scheme/host (hiding internal/load-balanced hosts).
        /// </summary>
        /// <param name="baseUri">The frontend base URL to rewrite onto.</param>
        /// <param name="url">The original URL.</param>
        /// <returns>The rewritten absolute URL, or null if the input was empty or invalid.</returns>
        public static string? RewriteUrl(Uri baseUri, string? url)
        {
            // Skip empty URLs
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            // Check if URL is relative (doesn't start with http:// or https://)
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                // Convert relative URL to absolute by prepending the base URL
                var pathAndQuery = url.StartsWith('/') ? url : "/" + url;

                return Uri.TryCreate(baseUri, pathAndQuery, out var absoluteUri)
                    ? absoluteUri.ToString()
                    : null;
            }

            // URL is absolute - keep its path/query but replace the scheme/host with the base
            if (Uri.TryCreate(url, UriKind.Absolute, out var originalUri))
            {
                return new UriBuilder(baseUri)
                {
                    Path = originalUri.AbsolutePath,
                    Query = originalUri.Query
                }.Uri.ToString();
            }

            return null;
        }
    }

    public static class ContentHelper
    {
        /// <summary>
        /// Used to generate a summary from main BodyText content if there is an empty Summary field.
        /// </summary>
        /// <param name="content">The content to generate the summary from</param>
        /// <param name="config">The configuration for how the summary should be generated</param>
        public static void GenerateSummary(IContent content, IOptions<ContentConfig> config, IUmbracoContextAccessor umbracoContextAccessor, ILogger<OnContentSaving> logger)
        {
            if (content == null || !content.HasProperty(PhConstants.Content.Summary) || !content.HasProperty(PhConstants.Content.ContentBlocks))
            {
                return;
            }

            try
            {
                var cultures = content.PublishedCultures; // is it multilingual?

                if (cultures == null || !cultures.Any())
                {
                    cultures = [null!]; // if not, we need to set the culture to be null. Urgh.
                }

                if (umbracoContextAccessor.TryGetUmbracoContext(out var umbracoContext))
                {
                    var publishedContent = umbracoContext.Content?.GetById(content.Key);

                    foreach (var culture in cultures)
                    {
                        object? summary = content.GetValue(PhConstants.Content.Summary, culture);

                        if (summary == null || string.IsNullOrWhiteSpace(summary.ToString()))
                        {
                            var contentBlocks = publishedContent?.Value<BlockListModel>(PhConstants.Content.ContentBlocks, culture);
                            var blogTextBlock = contentBlocks?.FirstOrDefault(x => x.Content.ContentType.Alias == PhConstants.Content.BlogTextBlock);

                            if (blogTextBlock != null)
                            {
                                var introText = blogTextBlock.Content.Value<string>(PhConstants.Content.IntroText);

                                if (!string.IsNullOrEmpty(introText))
                                {
                                    if (summary is IHtmlEncodedString || summary is HtmlString)
                                    {
                                        content.SetValue(PhConstants.Content.Summary, SummaryHelper.GetParagraphsFromHtml(introText, config.Value.AutoSummaryLength).ToString(), culture);
                                    }
                                    else // assume plain text
                                    {
                                        content.SetValue(PhConstants.Content.Summary, SummaryHelper.GetSummaryFromHtmlAsPlainText(introText, config.Value.AutoSummaryLength).ToString(), culture);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error generating summary in notification for content {id} {title}", content.Id, content.Name);
            }
        }
    }
}
