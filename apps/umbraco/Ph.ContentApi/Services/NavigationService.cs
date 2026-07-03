using Ph.BasePackage.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Contracts.Services;
using Ph.JobsBoard.Search;
using Ph.Modules;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace Ph.ContentApi.Services
{
    /// <summary>
    /// Service for building navigation data
    /// </summary>
    public sealed class NavigationService : INavigationService
    {
        private readonly ILocalizationService localizationService;
        private readonly ISiteService siteService;
        private readonly IVariationContextAccessor variationContextAccessor;

        public NavigationService(ILocalizationService localizationService, ISiteService siteService, IVariationContextAccessor variationContextAccessor)
        {
            this.localizationService = localizationService;
            this.siteService = siteService;
            this.variationContextAccessor = variationContextAccessor;
        }

        /// <summary>
        /// Gets the navigation response containing all locales and their navigation items
        /// </summary>
        /// <returns>A navigation API response with locale data</returns>
        public NavigationApiResponse GetNavigation()
        {
            var languages = localizationService.GetAllLanguages().ToArray();
            if (languages.Length == 0)
            {
                return CreateEmptyNavigationResponse();
            }

            // GetSiteSettings throws if the home node is unpublished or the SiteSettings child is missing.
            // That is intentional: navigation cannot be built without site settings, so a 500 is correct.
            var siteSettings = siteService.GetSiteSettings();

            var topNavigation = (siteSettings.Value<IEnumerable<IPublishedContent>>("topNavigation") ?? []).ToArray();

            var locales = new Dictionary<string, Locale>(languages.Length);

            foreach (var language in languages.OrderByDescending(o => o.IsDefault))
            {
                // Set VariationContext per locale: concurrent callers otherwise cross-talk
                // via VariationContextAccessor (consulted by ChildrenCollection/IsInMenu/Url fallbacks),
                // producing locales with empty key, wrong IsoCode, or zero nav items.
                var previous = variationContextAccessor.VariationContext;
                variationContextAccessor.VariationContext = new VariationContext(language.IsoCode);
                try
                {
                    // Fetch per-language so the correct variation context is used, and return null
                    // gracefully when the home node is unpublished for this language.
                    var homePage = siteService.TryGetHomePage();
                    var locale = CreateLocale(language, siteSettings, topNavigation, homePage);
                    locales[GetLocaleKey(locale)] = locale;
                }
                finally
                {
                    variationContextAccessor.VariationContext = previous;
                }
            }

            return new NavigationApiResponse
            {
                Locales = locales
            };
        }

        private static NavigationApiResponse CreateEmptyNavigationResponse() => new()
        {
            Locales = []
        };

        private static string GetLocaleKey(Locale locale)
        {
            var defaultPath = locale.DefaultPath.Trim('/');
            return !string.IsNullOrWhiteSpace(defaultPath) ? defaultPath : locale.IsoCode;
        }

        private Locale CreateLocale(ILanguage lang, SiteSettings siteSettings, IEnumerable<IPublishedContent> topNavigation, IPublishedContent? homePage)
        {
            var isoCode = lang.IsoCode;
            var defaultPath = GetDefaultPath(topNavigation, isoCode);

            return new Locale
            {
                IsDefault = lang.IsDefault,
                Label = lang.CultureInfo?.DisplayName ?? string.Empty,
                IsoCode = isoCode,
                DefaultPath = defaultPath,
                Navigation = topNavigation.Select(nav => CreateNavigationItem(nav, isoCode)).ToList(),
                HeaderImage = siteSettings.Value<MediaWithCrops>("headerNavImage", culture: isoCode),
                HeaderNavText = siteSettings.Value<string>("headerNavText", culture: isoCode) ?? string.Empty,
                ConversationalNavigationSettings = CreateConversationalNavigationSettings(lang, homePage)
            };
        }

        private static string GetDefaultPath(IEnumerable<IPublishedContent> topNavigation, string isoCode)
        {
            var root = topNavigation.FirstOrDefault()?.Root();
            return root?.Url(isoCode) ?? string.Empty;
        }

        private static NavigationItem CreateNavigationItem(IPublishedContent nav, string isoCode)
        {
            return new NavigationItem
            {
                Id = nav.Key,
                Title = nav.Name(isoCode) ?? string.Empty,
                Path = nav.Url(isoCode),
                Children = nav.ChildrenCollection(culture: isoCode)
                    .Where(x => x.IsInMenu() && x.IsPublished(isoCode))
                    .Select(subnav => CreateNavigationChild(subnav, isoCode))
                    .ToList()
            };
        }

        private static NavigationChild CreateNavigationChild(IPublishedContent subnav, string isoCode)
        {
            string path;
            if (subnav.ContentType.Alias != "redirect")
            {
                path = subnav.Url(isoCode);
            }
            else
            {
                var redirectLink = subnav.Value<Link>("redirectURL");
                path = redirectLink?.Content != null
                    ? redirectLink.Content.Url(isoCode)
                    : redirectLink?.Url ?? subnav.Url(isoCode);
            }

            return new NavigationChild
            {
                Id = subnav.Key,
                Title = subnav.Name(isoCode) ?? string.Empty,
                Path = path
            };
        }

        private ConversationalNavigationSettings CreateConversationalNavigationSettings(ILanguage lang, IPublishedContent? homePage)
        {
            var isoCode = lang.IsoCode;
            return new ConversationalNavigationSettings
            {
                PageNotFoundLinks = new PageNotFoundLinks
                {
                    HomePageLink = CreatePageNotFoundLinkItem(homePage, "Home", isoCode),
                    SitemapLink = CreatePageNotFoundLinkItem(siteService.GetSiteMapPage(), "Sitemap", isoCode),
                    JobBoardLink = CreatePageNotFoundLinkItem(homePage?.FirstChild(JobAliases.JobBoard.DocTypeAlias), "Search Jobs", isoCode),
                    SiteSearchLink = CreatePageNotFoundLinkItem(siteService.GetSiteSearchPage(), "Site Search", isoCode)
                },
                MastPrompts = homePage?.Value<IEnumerable<BlockListItem>>("mastPrompts", culture: isoCode)?.Where(z => z.Content is not null).Select(z => MapToMastPromptsModel(z.Content, isoCode)).ToList() ?? []
            };
        }

        private static PageNotFoundLinkItem CreatePageNotFoundLinkItem(IPublishedContent? page, string defaultTitle, string isoCode)
        {
            return new PageNotFoundLinkItem
            {
                Id = page?.Key,
                Path = page?.Url(isoCode) ?? string.Empty,
                Title = page?.Name(isoCode) ?? defaultTitle
            };
        }

        private static MastPrompt MapToMastPromptsModel(IPublishedElement prompt, string isoCode)
        {
            var rawLink = prompt.Value<Link>("link", culture: isoCode);
            var content = rawLink?.Content;

            // Value<Link>() returns a cached instance; clone with culture-specific Url to avoid cross-iteration corruption.
            var link = rawLink == null ? null : new Link
            {
                Name = rawLink.Name,
                Target = rawLink.Target,
                Type = rawLink.Type,
                Udi = rawLink.Udi,
                Url = content?.Url(isoCode) ?? rawLink.Url,
            };

            return new MastPrompt
            {
                Heading = prompt.Value<IHtmlEncodedString>("heading", culture: isoCode),
                Image = prompt.Value<MediaWithCrops>("image", culture: isoCode),
                BackgroundVideoURL = prompt.Value<string>("backgroundVideoURL", culture: isoCode),
                Link = link,
                PromptLink = new NavigationChild
                {
                    Id = content?.Key,
                    Title = content?.Name(isoCode) ?? string.Empty,
                    Path = content?.Url(isoCode) ?? rawLink?.Url ?? string.Empty,
                },
                Text = prompt.Value<string>("text", culture: isoCode),
            };
        }
    }
}
