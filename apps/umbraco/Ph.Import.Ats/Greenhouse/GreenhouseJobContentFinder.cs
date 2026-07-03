using Microsoft.AspNetCore.WebUtilities;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Jobs.Contracts;
using Umbraco.Cms.Core.Routing;

namespace Ph.Import.Ats.Greenhouse
{
    /// <summary>
    /// Content finder for Greenhouse Job Boards that redirects a request with gh_jid query string to a job (if found)
    /// </summary>
    /// <remarks>
    /// Greenhouse job boards often redirect to the career site but only pass on the gh_jid parameter in the query string. This helps redirect to the actual job detail.
    /// </remarks>
    public sealed class GreenhouseJobContentFinder : IContentFinder
    {
        private const string GhJobId = "gh_jid";

        private readonly IAzureSearchService azureSearchService;

        public GreenhouseJobContentFinder(IAzureSearchService azureSearchService)
        {
            this.azureSearchService = azureSearchService;
        }

        public async Task<bool> TryFindContent(IPublishedRequestBuilder request)
        {
            if (request.Uri.Query.Length == 0)
            {
                return false; // no query string, then ignore
            }

            var query = QueryHelpers.ParseQuery(request.Uri.Query);

            if (query.TryGetValue(GhJobId, out Microsoft.Extensions.Primitives.StringValues value))
            {
                string? id = value;

                if (!string.IsNullOrEmpty(id))
                {
                    id = id.ToLowerInvariant();

                    if (AzureDocumentHelper.IsValidAzureKey(id))
                    {
                        var job = await azureSearchService.GetVacancyByIdAsync<AzureJobBase>(id);

                        if (job != null)
                        {
                            var jobUrl = job.Url(request.Culture);

                            if (jobUrl.Trim('/').Equals(request.AbsolutePathDecoded.Trim('/'), StringComparison.OrdinalIgnoreCase)) // ignore if job detail to avoid redirect loops
                            {
                                return false;
                            }

                            query.Remove(GhJobId);

                            request.SetRedirect(jobUrl + query.ToQueryString());
                            return true;
                        }
                    }
                }
            }

            return false;
        }
    }
}
