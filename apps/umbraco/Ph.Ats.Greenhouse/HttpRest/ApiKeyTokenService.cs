using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using Ph.Rest;
using Umbraco.Cms.Core.Cache;

namespace Ph.Ats.Greenhouse.HttpRest
{
    /// <summary>
    /// Abstract class for Greenhouse token services that add an API key using basic auth
    /// </summary>
    public abstract class ApiKeyTokenService : ITokenService
    {
        protected readonly IOptions<IApiKeyConfig> config;
        protected readonly AppCaches appCaches;

        /// <summary>
        /// Gets the name of the cache key for this service
        /// </summary>
        protected abstract string CacheKeyName { get; }

        /// <summary>
        /// Gets how long the API key is cached
        /// </summary>
        protected virtual TimeSpan CacheTimeSpan => TimeSpan.FromMinutes(30);

        public ApiKeyTokenService(IOptions<IApiKeyConfig> config, AppCaches appCaches)
        {
            this.config = config;
            this.appCaches = appCaches;
        }

        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            if (!string.IsNullOrEmpty(config.Value.ApiKey))
            {
                headers.Authorization = new AuthenticationHeaderValue("Basic", token.Token);
            }
        }

        public Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            var token = appCaches.RuntimeCache.GetCacheItem<ApiKeyToken>(this.CacheKeyName);

            if (token == null)
            {
                string key = Base64Encode(config.Value.ApiKey + ":");
                token = new ApiKeyToken(key);
                appCaches.RuntimeCache.InsertCacheItem<ApiKeyToken>(this.CacheKeyName, () => token, this.CacheTimeSpan);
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
