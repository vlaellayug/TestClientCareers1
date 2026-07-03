using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Modules.Home;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Default <see cref="IBaseUrlResolver"/> implementation. Tries explicit config first, then Umbraco's
    /// back-office domain assignments, then the home page's absolute URL.
    /// </summary>
    public sealed class BaseUrlResolver : IBaseUrlResolver
    {
        private readonly IOptions<JobAlertConfig> config;
        private readonly IOptionsMonitor<WebRoutingSettings> webRoutingSettings;
        private readonly IDomainService domainService;
        private readonly ISiteService siteService;
        private readonly IUmbracoContextFactory umbracoContextFactory;
        private readonly ILogger<BaseUrlResolver> logger;

        public BaseUrlResolver(IOptions<JobAlertConfig> config, IOptionsMonitor<WebRoutingSettings> webRoutingSettings, IDomainService domainService, ISiteService siteService, IUmbracoContextFactory umbracoContextFactory, ILogger<BaseUrlResolver> logger)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.webRoutingSettings = webRoutingSettings ?? throw new ArgumentNullException(nameof(webRoutingSettings));
            this.domainService = domainService ?? throw new ArgumentNullException(nameof(domainService));
            this.siteService = siteService ?? throw new ArgumentNullException(nameof(siteService));
            this.umbracoContextFactory = umbracoContextFactory ?? throw new ArgumentNullException(nameof(umbracoContextFactory));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public Uri? Resolve() => ResolveWithSource().Url;

        public (Uri? Url, BaseUrlSource Source) ResolveWithSource()
        {
            // 1. JobAlerts-specific config wins — explicit per-feature override (e.g. staging that wants to email
            //    the production URL while the rest of the app is browseable at a staging hostname).
            var fromConfig = BaseUrlParsing.Parse(config.Value.SiteBaseUrl);
            if (fromConfig is not null)
            {
                return (fromConfig, BaseUrlSource.JobAlertsSiteBaseUrl);
            }

            // 2. Umbraco's own application-wide explicit URL setting. This is the canonical "what is the public
            //    URL of this site" config — set in Umbraco:CMS:WebRouting:UmbracoApplicationUrl. Used by
            //    webhooks, scheduled tasks, and notifications elsewhere in the app for the same purpose, so
            //    it's already populated in Production/Staging environments.
            var fromUmbracoSetting = BaseUrlParsing.Parse(webRoutingSettings.CurrentValue?.UmbracoApplicationUrl);
            if (fromUmbracoSetting is not null)
            {
                return (fromUmbracoSetting, BaseUrlSource.UmbracoApplicationUrl);
            }

            // We need an Umbraco context for any back-office content lookups (the resolver runs from a
            // background service that has no request context of its own).
            try
            {
                using var contextRef = umbracoContextFactory.EnsureUmbracoContext();

                // 3. Back-office domain assignments. The admin sets these to declare the public hostname of the
                //    site — useful when UmbracoApplicationUrl isn't configured but Domains and Languages is.
                var homePage = TryGetHomePage();
                if (homePage is not null)
                {
                    var fromDomain = TryGetUrlFromAssignedDomain(homePage.Id);
                    if (fromDomain is not null)
                    {
                        return (fromDomain, BaseUrlSource.UmbracoDomain);
                    }

                    // 4. Last resort: ask Umbraco for the home page's absolute URL. Works in dev where Kestrel
                    //    returns localhost, less reliable in production.
                    var fromHomePage = TryGetUrlFromHomePage(homePage);
                    if (fromHomePage is not null)
                    {
                        return (fromHomePage, BaseUrlSource.HomePageUrl);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "BaseUrlResolver: failed while attempting to derive a base URL from Umbraco. Will fall back to explicit config only.");
            }

            return (null, BaseUrlSource.None);
        }

        private HomePage? TryGetHomePage()
        {
            try
            {
                return siteService.GetHomePage();
            }
            catch (Exception ex)
            {
                // GetHomePage throws if there's no Home node — that's a content-shape problem, not a resolver problem.
                logger.LogDebug(ex, "BaseUrlResolver: could not load home page (typically because the site has no Home node yet).");
                return null;
            }
        }

        private Uri? TryGetUrlFromAssignedDomain(int homePageId)
        {
            var assigned = domainService.GetAssignedDomains(homePageId, includeWildcards: true)?.ToList();
            if (assigned is null || assigned.Count == 0)
            {
                return null;
            }

            // Prefer non-wildcard domains (an explicit public hostname beats a wildcard fallback).
            var ordered = assigned
                .OrderBy(d => string.IsNullOrEmpty(d.DomainName) || d.DomainName.StartsWith('*') ? 1 : 0)
                .ThenBy(d => d.SortOrder);

            return BaseUrlParsing.FirstUsable(ordered.Select(d => d.DomainName));
        }

        private Uri? TryGetUrlFromHomePage(IPublishedContent homePage)
        {
            try
            {
                var url = homePage.Url(mode: UrlMode.Absolute);
                return BaseUrlParsing.Parse(url);
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "BaseUrlResolver: home page absolute URL lookup failed.");
                return null;
            }
        }
    }

    /// <summary>
    /// Pure parsing helpers extracted from <see cref="BaseUrlResolver"/> so they can be unit-tested without
    /// dragging in Umbraco's context factory / domain service.
    /// </summary>
    /// <remarks>
    /// Internal so the test project (via <c>InternalsVisibleTo</c>) can exercise edge cases — domain names
    /// arrive in three shapes from the Umbraco back office and getting the parse wrong silently breaks email links.
    /// </remarks>
    internal static class BaseUrlParsing
    {
        /// <summary>
        /// Parse a single value that may be a full URL, a bare host, a relative path, or empty/junk.
        /// Returns a host-only absolute URI, or null if nothing usable could be derived.
        /// </summary>
        public static Uri? Parse(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            var trimmed = raw.Trim();

            // Reject Umbraco's "no URL available" sentinel.
            if (trimmed == "#")
            {
                return null;
            }

            // 1. Already a full URL — accept if http/https.
            if (TryParseAbsolute(trimmed, out var asUrl))
            {
                return Strip(asUrl);
            }

            // 2. Relative path ("/en") — unusable for our purposes.
            if (trimmed.StartsWith('/'))
            {
                return null;
            }

            // 3. Wildcard pattern ("*.example.com") — a routing pattern, not a real hostname we can dial.
            if (trimmed.StartsWith('*'))
            {
                return null;
            }

            // 4. Bare host ("www.example.com") — assume HTTPS. Operator can override with explicit SiteBaseUrl
            //    if the site is genuinely HTTP-only.
            // Skip if the input already declared a scheme that we rejected above (e.g. "ftp://...") — we
            // don't want to silently re-prefix it with https and pretend that's what the operator meant.
            if (trimmed.Contains("://"))
            {
                return null;
            }

            if (TryParseAbsolute($"https://{trimmed}", out var asHttps))
            {
                return Strip(asHttps);
            }

            return null;
        }

        /// <summary>
        /// Walks a sequence of candidate domain strings and returns the first one that parses to a usable
        /// absolute URI. Used to prefer the operator's first configured domain over later ones.
        /// </summary>
        public static Uri? FirstUsable(IEnumerable<string?> candidates)
        {
            foreach (var candidate in candidates)
            {
                var parsed = Parse(candidate);
                if (parsed is not null)
                {
                    return parsed;
                }
            }
            return null;
        }

        private static bool TryParseAbsolute(string value, out Uri parsed)
            => Uri.TryCreate(value, UriKind.Absolute, out parsed!)
               && (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps);

        /// <summary>
        /// Reduces a parsed URL to scheme + host (+ port if non-default) so a stray path on a configured
        /// domain doesn't pollute every email link.
        /// </summary>
        private static Uri Strip(Uri url)
        {
            var builder = new UriBuilder(url.Scheme, url.Host)
            {
                Port = url.IsDefaultPort ? -1 : url.Port
            };
            return builder.Uri;
        }
    }
}
