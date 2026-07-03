using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using Ph.EasyApply.Api.Gem;
using Ph.Rest;

namespace Ph.EasyApply.Api.Gem.HttpRest
{
    /// <summary>
    /// Used to set the GEM API key in REST requests with <see cref="GemRestClient"/>.
    /// Also adds the X-Application-Secret which is required.
    /// </summary>
    public sealed class GemApiKeyTokenService : ITokenService
    {
        private readonly IOptions<GemConfig> config;
        private readonly IAccessToken apiKeyToken;

        public GemApiKeyTokenService(IOptions<GemConfig> config)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            apiKeyToken = new ApiKeyToken(config.Value.ApiKey);
        }

        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            headers.Add("X-API-Key", token.Token);
            headers.Add("X-Application-Secret", config.Value.ApiSecret);
        }

        public Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(apiKeyToken);
        }
    }
}
