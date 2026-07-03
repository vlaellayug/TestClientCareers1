using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using System.Globalization;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Language
{
    /// <summary>
    /// Service used to return different languages available for a given request
    /// </summary>
    public sealed class LanguageService : ILanguageService
    {
        private readonly AppCaches appCaches;

        public LanguageService(AppCaches appCaches)
        {
            this.appCaches = appCaches ?? throw new ArgumentNullException(nameof(appCaches));
        }

        /// <summary>
        /// Generates the list of languages for the page dropdown. If there is a parallel page using same culture then this is used, otherwise it falls back to the nearest ancestor URL.
        /// </summary>
        /// <param name="currentPage">The currently viewed page</param>
        /// <param name="currentCulture">The current culture</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="includeQueryString">Whether to add the current query string to the alternative language URL</param>
        /// <param name="queryParamsToIgnore">Any additional optional query string params to strip when <paramref name="includeQueryString"/> is true</param>
        /// <returns>A list of languages and cultures</returns>
        public List<CultureUrl> GetLanguageList(IPublishedContent currentPage, string currentCulture, HttpRequest request, bool includeQueryString = true, IEnumerable<string>? queryParamsToIgnore = null)
        {
            var home = currentPage.HomePage();

            if (home == null)
            {
                return [];
            }

            var rootCultures = GetRootCultures(home, this.appCaches);
            var pageCultures = currentPage.Cultures.Select(x => x.Value);

            var mapped = new List<CultureUrl>(rootCultures.Count);

            foreach (var root in rootCultures)
            {
                var mappedPage = GetLanguageFor(currentPage, root.Culture, request, home, includeQueryString, queryParamsToIgnore);

                if (mappedPage != null)
                {
                    mappedPage.Current = mappedPage.Culture.InvariantEquals(currentCulture);
                    mapped.Add(mappedPage);
                }
            }

            return mapped;
        }

        /// <summary>
        /// Gets the "parallel" page to the passed in page for the given culture
        /// </summary>
        /// <param name="currentPage">The current page</param>
        /// <param name="culture">The requested culture code</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="homePage">The home page - if not provided it falls back to the home of the <paramref name="currentPage"/></param>
        /// <param name="includeQueryString">Whether to add the current query string to the alternative language URL</param>
        /// <param name="queryParamsToIgnore">Any additional optional query string params to strip when <paramref name="includeQueryString"/> is true</param>
        /// <returns>Details about the page</returns>
        public CultureUrl? GetLanguageFor(IPublishedContent currentPage, string culture, HttpRequest request, IPublishedContent? homePage = null, bool includeQueryString = true, IEnumerable<string>? queryParamsToIgnore = null)
        {
            CultureUrl? mappedPage = null;

            // Get the first page that has a template and a published URL with this culture
            var alternativePage = currentPage.AncestorsOrSelf().FirstOrDefault(x => x.HasTemplate() && x.IsInvariantOrHasCulture(culture) && x.HasUrlFor(culture));

            if (alternativePage != null)
            {
                mappedPage = new CultureUrl()
                {
                    Culture = culture,
                    Url = alternativePage.Url(culture)
                };
            }
            else // fallback to home
            {
                homePage ??= currentPage.HomePage();

                mappedPage = new CultureUrl()
                {
                    Culture = culture,
                    Url = homePage?.Url(culture) ?? "#"
                };
            }

            if (string.IsNullOrEmpty(mappedPage.Url) || mappedPage.Url == "#")
            {
                return null;
            }

            mappedPage.DisplayName = GetDisplayName(mappedPage.Culture);

            if (includeQueryString && request?.QueryString != null && request.Query.Count > 0)
            {
                var qs = new QueryStringHelper(request.Query);
                qs.Remove("page");

                if (queryParamsToIgnore != null)
                {
                    foreach (var p in queryParamsToIgnore)
                    {
                        qs.Remove(p);
                    }
                }

                mappedPage.Url += qs.ToString();
            }

            return mappedPage;
        }

        /// <summary>
        /// Gets the "friendly" name to display for the culture code
        /// </summary>
        /// <param name="culture">The culture code</param>
        /// <returns>A friendly name</returns>
        private static string GetDisplayName(string culture)
        {
            return new CultureInfo(culture).NativeName; // this uses native .NET name
        }

        private static List<PublishedCultureInfo> GetRootCultures(IPublishedContent currentPage, AppCaches caches)
        {
            return caches.RuntimeCache.GetUmbracoCacheItem("RootCultures", () => currentPage.Cultures.Select(x => x.Value).OrderBy(x => x.Culture).ToList()) ?? [];
        }
    }
}
