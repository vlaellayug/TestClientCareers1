using Ph.BasePackage.Services;
using Ph.Modules.Blog;
using Ph.Modules.Cookies;
using Ph.Modules.Events.Beamery;
using Ph.Modules.Events.Umbraco;
using Ph.Modules.Home;
using Ph.Modules.Locations;
using Ph.Modules.NotFound;
using Ph.Modules.Search;
using Ph.Modules.Teams;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

namespace Ph.Modules.Services
{
    /// <inheritdoc/>
    public class SiteService : ISiteService
    {
        private readonly Lazy<IUmbracoContextFactory> umbracoContextFactory;
        private readonly Lazy<IVariationContextAccessor> variationContextAccessor;
        private readonly Lazy<IDefaultLanguageService> defaultLanguageService;

        public SiteService(Lazy<IUmbracoContextFactory> umbracoContextFactory, Lazy<IVariationContextAccessor> variationContextAccessor, Lazy<IDefaultLanguageService> defaultLanguageService)
        {
            this.umbracoContextFactory = umbracoContextFactory;
            this.variationContextAccessor = variationContextAccessor;
            this.defaultLanguageService = defaultLanguageService;
        }

        /// <inheritdoc/>
        public SiteSettings GetSiteSettings()
        {
            using (var _ = umbracoContextFactory.Value.EnsureUmbracoContext())
            {
                return this.GetHomePage().FirstChild<SiteSettings>() ?? throw new InvalidOperationException("The Site Settings node needs to have been created before we can use this service");
            }
        }

        /// <inheritdoc/>
        public HomePage GetHomePage()
        {
            var culture = EnsureEffectiveCulture();

            return TryGetHomePage(culture)
                   ?? throw new InvalidOperationException(
                       $"A Home node needs to have been created and published in the language {culture}.");
        }

        /// <inheritdoc/>
        public HomePage? TryGetHomePage()
        {
            return TryGetHomePage(EnsureEffectiveCulture());
        }

        private HomePage? TryGetHomePage(string culture)
        {
            using var contextRef = umbracoContextFactory.Value.EnsureUmbracoContext();

            var content = contextRef.UmbracoContext.Content
                ?? throw new ArgumentNullException(nameof(contextRef.UmbracoContext.Content), "The root Umbraco content is null (which is worrying).");

            return content.GetAtRoot(culture).FirstOrDefault(x => x.IsDocumentType("home")) as HomePage;
        }

        private string EnsureEffectiveCulture()
        {
            var accessor = variationContextAccessor.Value;
            var currentContext = accessor.VariationContext;

            if (!string.IsNullOrWhiteSpace(currentContext?.Culture) &&
                defaultLanguageService.Value.SiteHasLanguageConfigured(currentContext.Culture))
            {
                return currentContext.Culture;
            }

            var defaultContext = defaultLanguageService.Value.GetDefaultVariationContext();

            // Keeps old fallback behaviour for downstream Umbraco APIs that use the ambient VariationContext.
            accessor.VariationContext = defaultContext;

            return defaultContext.Culture;
        }

        /// <inheritdoc/>
        public LocationListing? GetLocationsPage() => GetHomeChild<LocationListing>();

        /// <inheritdoc/>
        public TeamListing? GetTeamsPage() => GetHomeChild<TeamListing>();

        /// <inheritdoc/>
        public BlogListing? GetBlog() => GetHomeChild<BlogListing>();

        /// <inheritdoc/>
        public SiteSearch? GetSiteSearchPage() => GetHomeChild<SiteSearch>();

        /// <inheritdoc/>
        public Sitemap? GetSiteMapPage() => GetHomeChild<Sitemap>();

        /// <inheritdoc/>
        public PageNotFound? Get404Page() => GetHomeChild<PageNotFound>();

        /// <inheritdoc/>
        public JobAlertSettings? GetJobAlertSettings() => GetChildSettings<JobAlertSettings>("jobAlertSettings");

        /// <inheritdoc/>
        public JobDataSettings? GetJobDataSettings() => GetChildSettings<JobDataSettings>("jobDataSettings");

        /// <inheritdoc/>
        public CompanyDataSettings? GetCompanyDataSettings() => GetChildSettings<CompanyDataSettings>("companyDataSettings");

        /// <inheritdoc/>
        public CookiePage? GetCookiesPage() => GetHomeChild<CookiePage>();

        /// <inheritdoc/>
        public RecognitionsSettings? GetRecognitionSettings() => GetChildSettings<RecognitionsSettings>("recognitionsSettings");

        /// <inheritdoc/>
        public EventListing? GetEventsPage() => GetHomeChild<EventListing>();

        /// <inheritdoc/>
        public BeameryEventListing? GetBeameryEventsPage() => GetHomeChild<BeameryEventListing>();

        /// <inheritdoc/>
        public IPublishedContent? GetBlogRssFeedPage()
        {
            using (var _ = umbracoContextFactory.Value.EnsureUmbracoContext())
            {
                return this.GetBlog()?.ChildrenForAllCultures?.FirstOrDefault(x => x.IsDocumentType("blogRssFeed"));
            }
        }

        private T? GetHomeChild<T>() where T : class, IPublishedContent
        {
            var culture = EnsureEffectiveCulture();
            return TryGetHomePage(culture)?.FirstChild<T>(culture);
        }

        private T? GetChildSettings<T>(string alias) where T : PublishedContentModel
        {
            using (var _ = umbracoContextFactory.Value.EnsureUmbracoContext())
            {
                return this.GetSiteSettings().ChildrenForAllCultures?.FirstOrDefault(x => x.IsDocumentType(alias)) as T;
            }
        }
    }
}
