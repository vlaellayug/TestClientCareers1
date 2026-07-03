using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.HttpRest
{
    /// <summary>
    /// Token service that uses Basic Authentication
    /// </summary>
    /// <remarks>
    /// BasicAuth is now deprecated so this won't be used in production.
    /// </remarks>
    public sealed class BasicAuthTokenService : ITokenService
    {
        private static readonly AlwaysValidToken AccessToken = new();
        private readonly AuthenticationHeaderValue _authHeader;

        public BasicAuthTokenService(IOptions<SuccessFactorsConfig> options)
        {
            var basic = options.Value.BasicAuth;

            var credentials = $"{basic.Username}:{basic.Password}";
            var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials));

            _authHeader = new AuthenticationHeaderValue("Basic", base64);
        }

        public Task<IAccessToken> GetAuthToken(HttpClient client,CancellationToken cancellationToken = default)
            => Task.FromResult<IAccessToken>(AccessToken);

        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            // Overwrite safely (no duplicates, no exceptions)
            headers.Authorization = _authHeader;
        }
    }
}
