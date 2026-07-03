using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.HttpRest
{
    /// <summary>
    /// SuccessFactors token service that adds an API key to the request headers
    /// This only works with sandbox and is not used in production.
    /// </summary>
    public sealed class ApiKeyTokenService : ITokenService
    {
        private readonly ApiKeyToken _token;

        public ApiKeyTokenService(IOptions<SuccessFactorsConfig> options)
        {
            var apiKey = options.Value.ApiKeyAuth.ApiKey;

            _token = new ApiKeyToken
            {
                Token = apiKey
            };
        }

        public Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
            => Task.FromResult<IAccessToken>(_token);

        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            if (!string.IsNullOrEmpty(token.Token))
            {
                headers.Remove("APIKey");
                headers.Add("APIKey", token.Token);
            }
        }
    }
}
