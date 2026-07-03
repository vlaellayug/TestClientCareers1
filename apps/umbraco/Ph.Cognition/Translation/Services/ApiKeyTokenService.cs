using Microsoft.Extensions.Options;
using Ph.Rest;
using System.Net.Http.Headers;

namespace Ph.Cognition.Translation.Services
{
    /// <summary>
    /// Token service that adds the MS Translate API key to the request header
    /// </summary>
    public sealed class ApiKeyTokenService : ITokenService
    {
        private static IAccessToken? accessToken;

        public ApiKeyTokenService(IOptions<TranslationConfig> config)
        {
            accessToken ??= new ApiAccessToken(config.Value);
        }

        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            headers.Add("Ocp-Apim-Subscription-Key", token.Token);
        }

        public Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(accessToken ?? new ApiAccessToken());
        }
    }

    /// <summary>
    /// The API access token
    /// </summary>
    public sealed class ApiAccessToken : IAccessToken
    {
        public ApiAccessToken()
        {
            Token = string.Empty;
        }

        public ApiAccessToken(TranslationConfig config)
        {
            Token = config.ApiKey;
        }

        public string Token { get; private set; }

        public DateTimeOffset Expires => DateTimeOffset.MaxValue;

        public bool IsValid => true;
    }
}
