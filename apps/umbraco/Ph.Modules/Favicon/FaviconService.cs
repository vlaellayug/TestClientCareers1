using Ph.BasePackage.Extensions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Web;

namespace Ph.Modules.Favicon
{
    /// <summary>
    /// Retrieves and caches the site favicon URL from Umbraco Site Settings.
    /// </summary>
    /// <remarks>
    /// The favicon URL is cached using Umbraco's runtime cache, which is automatically
    /// cleared when content is published. This ensures the favicon stays in sync with
    /// CMS changes while avoiding repeated database/content lookups.
    /// </remarks>
    public sealed class FaviconService : IFaviconService
    {
        private const string CacheKey = "FaviconUrl";

        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly ISiteService siteService;
        private readonly AppCaches appCaches;

        public FaviconService(IUmbracoContextFactory umbracoContextFactory, ISiteService siteService, AppCaches appCaches)
        {
            this.umbracoContextFactory = umbracoContextFactory;
            this.siteService = siteService;
            this.appCaches = appCaches;
        }

        /// <inheritdoc />
        public string? GetFaviconUrl()
        {
            if (appCaches.RuntimeCache.TryGetItemFromUmbracoCache<string>(CacheKey, out var cachedUrl))
            {
                return cachedUrl;
            }

            try
            {
                string? faviconUrl;

                // We must ensure an Umbraco context exists for the duration of accessing media properties.
                // Although SiteService.GetSiteSettings() creates its own context internally, it disposes
                // immediately after returning. We need the context to remain active while accessing
                // siteSettings.Favicon.Url() to avoid "invalid snapshot" errors.
                using (umbracoContextFactory.EnsureUmbracoContext())
                {
                    var siteSettings = siteService.GetSiteSettings();
                    faviconUrl = siteSettings.Favicon?.Url();
                }

                if (!string.IsNullOrEmpty(faviconUrl))
                {
                    appCaches.RuntimeCache.AddToUmbracoCache(CacheKey, faviconUrl);
                }

                return faviconUrl;
            }
            catch
            {
                // Returns null if Site Settings don't exist yet or Umbraco isn't fully initialized
                return null;
            }
        }
    }
}
