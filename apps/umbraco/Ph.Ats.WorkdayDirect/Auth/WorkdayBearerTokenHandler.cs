using System.Net.Http.Headers;
using Ph.Ats.WorkdayDirect.Constants;

namespace Ph.Ats.WorkdayDirect.Auth
{
    /// <summary>
    /// Used to fetch and add the OAuth bearer token to the request headers for Workday API calls.
    /// </summary>
    public sealed class WorkdayBearerTokenHandler(IWorkdayAuthService workdayAuthService) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Extract Language Context from Request Options
            // If the client didn't set it, this defaults to null, which Auth Service handles as "Default"
            request.Options.TryGetValue(WorkdayRequestOptions.LanguageCode, out string? languageCode);

            // Get the token for that specific language
            var accessToken = await workdayAuthService.GetAccessTokenAsync(languageCode, useCache: true, cancellationToken);

            // Add to header
            if (!string.IsNullOrEmpty(accessToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}