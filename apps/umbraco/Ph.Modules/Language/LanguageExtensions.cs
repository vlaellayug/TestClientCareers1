using Microsoft.AspNetCore.Http;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Language
{
    public static class LanguageExtensions
    {
        /// <summary>
        /// Generates the list of languages for the nav dropdown. If there is a parallel page using same culture then this is used, otherwise it falls back to the nearest ancestor URL.
        /// </summary>
        /// <param name="currentPage">The currently viewed page</param>
        /// <param name="currentCulture">The current culture</param>
        /// <param name="caches">The Umbraco caches</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="includeQueryString">Whether to add the current query string to the alternative language URL</param>
        /// <param name="queryParamsToIgnore">Any additional optional query string params to strip when <paramref name="includeQueryString"/> is true</param>
        /// <returns>A list of languages and cultures</returns>
        public static List<CultureUrl> GetCurrentLanguageList(this IPublishedContent currentPage, string currentCulture, AppCaches caches, HttpRequest request, bool includeQueryString = true, IEnumerable<string>? queryParamsToIgnore = null)
        {
            var languageService = new LanguageService(caches);
            return languageService.GetLanguageList(currentPage, currentCulture, request, includeQueryString, queryParamsToIgnore);
        }
    }
}
