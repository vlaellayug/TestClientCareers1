using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using Ph.Rest;
using Umbraco.Cms.Core.Cache;

namespace Ph.Ats.Ashby.HttpRest
{
    /// <summary>
    /// Adds the Ashby API key to outbound requests using HTTP Basic auth (api-key as username, blank password).
    /// </summary>
    public sealed class AshbyTokenService : ITokenService
    {
        private const string CacheKeyName = "Ashby.ApiKey";
        private static readonly TimeSpan CacheTimeSpan = TimeSpan.FromMinutes(30);

        private readonly IOptions<AshbyConfig> config;
        private readonly AppCaches appCaches;

        public AshbyTokenService(IOptions<AshbyConfig> config, AppCaches appCaches)
        {
            this.config = config;
            this.appCaches = appCaches;
        }

        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            if (token?.IsValid == true)
            {
                headers.Authorization = new AuthenticationHeaderValue("Basic", token.Token);
            }
        }

        public Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            var token = appCaches.RuntimeCache.GetCacheItem<ApiKeyToken>(CacheKeyName);

            if (token == null)
            {
                string key = Base64Encode(config.Value.ApiKey + ":");
                token = new ApiKeyToken(key);
                appCaches.RuntimeCache.InsertCacheItem<ApiKeyToken>(CacheKeyName, () => token, CacheTimeSpan);
            }

            return Task.FromResult((IAccessToken)token);
        }

        private static string Base64Encode(string plainText)
        {
            var plainTextBytes = Encoding.UTF8.GetBytes(plainText);
            return Convert.ToBase64String(plainTextBytes);
        }
    }
}
