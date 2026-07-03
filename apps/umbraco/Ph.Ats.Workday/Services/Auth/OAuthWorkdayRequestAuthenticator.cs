using System.Net.Http.Headers;
using Ph.Rest;

namespace Ph.Ats.Workday.Services.Auth
{
    /// <summary>
    /// Used to add OAuth authentication to the HTTP request headers for Workday report retrieval. 
    /// This is used when the WorkdayAtsConfig is set to use OAuth authentication for accessing the RaaS report.
    /// </summary>
    public sealed class OAuthWorkdayRequestAuthenticator : IWorkdayRequestAuthenticator
    {
        private readonly ITokenService tokenService;

        public OAuthWorkdayRequestAuthenticator(ITokenService tokenService)
        {
            this.tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
        }

        public async Task<IAccessToken?> ApplyAsync(HttpRequestHeaders headers, HttpClient client, CancellationToken cancellationToken = default)
        {
            var token = await tokenService.GetAuthToken(client, cancellationToken);

            if (!token.IsValid)
            {
                throw new InvalidTokenException($"The {typeof(ITokenService)} API token is invalid: " + token);
            }

            tokenService.AddTokenToHeader(headers, token);
            return token;
        }
    }
}
