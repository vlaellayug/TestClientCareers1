using Ph.Dashboards.Models;

namespace Ph.Dashboards.Services
{
    public interface IOpenAIUmbracoService
    {
        Task<AdviserResponse?> AdviseAsync(AdviserRequest request, CancellationToken cancellationToken = default);

        Task<IEnumerable<string>> GenerateBlogSuggestionsAsync(OpenAIBlogRequest request, CancellationToken cancellationToken = default);

        Task<AdviserResponse> GetMetaDescriptionForPageAsync(AdviserMetaRequest request, CancellationToken cancellationToken = default);

        Task<string> GetSuggestedOpeningParagraphAsync(ContentRequest request, CancellationToken cancellationToken = default);

        Task<AdviserScoreResponse?> ScoredAdviseAsync(AdviserRequest request, CancellationToken cancellationToken = default);
    }
}