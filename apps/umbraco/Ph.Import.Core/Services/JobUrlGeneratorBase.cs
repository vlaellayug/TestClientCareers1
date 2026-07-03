using Microsoft.Extensions.Options;
using Ph.BasePackage.Core;
using Ph.Import.Core.Models;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// The base URL generator for jobs
    /// </summary>
    public abstract class JobUrlGeneratorBase<T> : IUrlGenerator<T> where T : class
    {
        protected readonly IShortStringHelper shortStringHelper;
        protected readonly IUmbracoContextFactory umbracoContextFactory;
        protected readonly AppCaches appCaches;
        protected readonly ILocalizationService localizationService;
        protected readonly IOptions<ImportConfig> importConfig;

        public JobUrlGeneratorBase(IShortStringHelper shortStringHelper, IUmbracoContextFactory umbracoContextFactory, AppCaches appCaches, ILocalizationService localizationService, IOptions<ImportConfig> importConfigOptions)
        {
            this.shortStringHelper = shortStringHelper ?? throw new ArgumentNullException(nameof(shortStringHelper));
            this.umbracoContextFactory = umbracoContextFactory ?? throw new ArgumentNullException(nameof(umbracoContextFactory));
            this.appCaches = appCaches ?? throw new ArgumentNullException(nameof(appCaches));
            this.localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
            this.importConfig = importConfigOptions ?? throw new ArgumentNullException(nameof(importConfigOptions));
        }

        /// <summary>
        /// Gets the 1-based position of the job ID in the URL string
        /// </summary>
        /// <remarks>
        /// We need to be able to identify which segment represents the ID for extracting it
        /// This is normally 3 for multilingual sites as they contain the language code as part of the URL. For ones with no culture it would normally be 2.
        /// </remarks>
        public virtual int IdUrlPosition => this.importConfig.Value.IdUrlPosition;

        /// <summary>
        /// Generates a content URL for each available culture and sets the default URL (based on default language)
        /// </summary>
        /// <param name="job">The content (eg. job)</param>
        /// <returns>An array of URLs with corresponding culture</returns>
        public abstract IJobUrl[] GenerateUrls(T job);

        /// <summary>
        /// This gets the base URLs and cultures based on the URL of the job board
        /// It also gets the default language ISO code
        /// It caches results using a sliding expiry of 30 mins
        /// </summary>
        /// <returns>The base URLs</returns>
        public virtual List<IJobUrl> GetBaseUrls()
        {
            return appCaches.RuntimeCache.GetCacheItem("Ph.BaseJobboardUrlsList", () => GetLiveUrls(), TimeSpan.FromMinutes(30), isSliding: true) ?? [];

            List<IJobUrl> GetLiveUrls()
            {
                var baseUrls = new List<IJobUrl>();

                using (var context = this.umbracoContextFactory.EnsureUmbracoContext())
                {
                    var defaultCulture = localizationService.GetDefaultLanguageIsoCode();

                    var rootContent = context.UmbracoContext.Content?.GetAtRoot(defaultCulture);
                    var home = rootContent?.FirstOrDefault(x => x.IsDocumentType("home"));
                    var jobBoard = home?.FirstChild(x => x.IsDocumentType("jobBoard"), culture: defaultCulture);

                    if (jobBoard != null)
                    {
                        foreach (var culture in jobBoard.Cultures)
                        {
                            baseUrls.Add(new JobUrl()
                            {
                                Culture = culture.Key,
                                Url = jobBoard.Url(culture: culture.Key),
                                // To handle single language sites the culture key is null 
                                // we're setting this to IsDefault=true if it is null as it implies there are no other cultures available
                                IsDefault = string.IsNullOrEmpty(culture.Key) || culture.Key.InvariantEquals(defaultCulture)
                            });
                        }
                    }
                }

                return baseUrls;
            }
        }

        /// <summary>
        /// Gets the job identifier from the given job URL
        /// </summary>
        /// <param name="url">The job URL</param>
        /// <param name="identifier">The identifier, when true</param>
        /// <returns>True if identifier found, which is passed as the out parameter; false if not found</returns>
        public virtual bool TrytGetIdentifier(Uri url, out string identifier)
        {
            identifier = string.Empty;

            if (url.Segments.Length <= this.IdUrlPosition)
            {
                return false;
            }

            identifier = url.Segments[this.IdUrlPosition];

            if (!string.IsNullOrEmpty(identifier))
            {
                identifier = identifier.TrimEnd('/');
                return true;
            }

            return false;
        }

        /// <summary>
        /// Determines if the path contains a valid content path based on the culture
        /// </summary>
        /// <param name="path">The current URL path</param>
        /// <param name="culture">The current culture</param>
        /// <returns>True if the URL starts with the same path as the base listing URL (eg. job board)</returns>
        /// <remarks>We need this to determine if a URL is a content URL so we know we can use our custom content finder to parse out the ID</remarks>
        public virtual bool IsExpectedBasePath(string path, string? culture)
        {
            var baseUrls = this.GetBaseUrls();

            var cultureUrl = baseUrls.FirstOrDefault(x => x.Culture.InvariantEquals(culture));

            return cultureUrl == null || (cultureUrl != null && path.InvariantStartsWith(cultureUrl.Url));
        }
    }
}
