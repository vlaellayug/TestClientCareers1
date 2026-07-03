using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.CultureHq.HttpRest
{
    /// <summary>
    /// Supplies the static trusted-partner Bearer token to CultureHQ requests made with
    /// <see cref="CultureHqRestClient"/>.
    /// </summary>
    /// <remarks>
    /// The token is a long-lived secret read from <see cref="CultureHqConfig"/>; there is no
    /// OAuth round-trip. <see cref="ApiKeyToken.IsValid"/> guards an empty token, so a
    /// missing token surfaces as a 401 from <see cref="RestClientBase"/> rather than an
    /// unauthenticated request.
    /// </remarks>
    public sealed class CultureHqTokenService : ITokenService
    {
        private readonly IAccessToken token;

        public CultureHqTokenService(IOptions<CultureHqConfig> config)
        {
            ArgumentNullException.ThrowIfNull(config);
            token = new ApiKeyToken(config.Value.Token ?? string.Empty);
        }

        /// <summary>
        /// Adds the trusted-partner token as a Bearer Authorization header.
        /// </summary>
        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        }

        /// <summary>
        /// Returns the static token built from configuration.
        /// </summary>
        public Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(token);
        }
    }
}
