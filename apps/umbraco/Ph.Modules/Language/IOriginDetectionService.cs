using Microsoft.AspNetCore.Http;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Language
{
    /// <summary>
    /// Service for detecting origins
    /// </summary>
    public interface IOriginDetectionService
    {
        Task<LangData> GetSuggestedSite(IPublishedContent currentPage, HttpRequest request, string countryCode, string[]? siteCodes = null, string[]? languageCodes = null, string? jobId = null, CancellationToken cancellationToken = default);
    }
}