using Microsoft.AspNetCore.Http;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Language
{
    public interface ILanguageService
    {
        CultureUrl? GetLanguageFor(IPublishedContent currentPage, string culture, HttpRequest request, IPublishedContent? homePage = null, bool includeQueryString = true, IEnumerable<string>? queryParamsToIgnore = null);

        List<CultureUrl> GetLanguageList(IPublishedContent currentPage, string currentCulture, HttpRequest request, bool includeQueryString = true, IEnumerable<string>? queryParamsToIgnore = null);
    }
}