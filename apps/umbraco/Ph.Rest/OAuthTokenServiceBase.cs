using Microsoft.Extensions.Caching.Memory;
using System.Net.Http.Headers;

namespace Ph.Rest
{
    /// <summary>
    /// Base class for getting OAuth tokens
    /// </summary>
    public abstract class OAuthTokenServiceBase : ITokenService
    {
        private readonly IMemoryCache memoryCache;

        public OAuthTokenServiceBase(IMemoryCache memoryCache)
        {
            this.memoryCache = memoryCache;
        }

        /// <summary>
        /// Gets the Workday Oauth authorisation token, using caching
        /// </summary>
        /// <param name="client">The HTTP client</param>
        /// <returns>A token instance</returns>
        public abstract Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds the token to the header. By default using "Bearer".
        /// </summary>
        /// <param name="headers">The headers to add to</param>
        /// <param name="token">The token to add</param>
        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        }

        /// <summary>
        /// Gets the OAuth token from a cache, if available
        /// </summary>
        /// <param name="cacheKey">The unique cache key</param>
        /// <param name="now">The current date/time offset</param>
        /// <returns>The token if cached and valid; otherwise null</returns>
        protected virtual OAuthToken? GetCachedAuthToken(string cacheKey, DateTimeOffset now)
        {
            if (memoryCache.TryGetValue(cacheKey, out OAuthToken? token))
            {
                if (token != null && token.IsValid && now < token.Expires)
                {
                    return token;
                }
                else
                {
                    memoryCache.Remove(cacheKey);
                }
            }

            return null;
        }

        /// <summary>
        /// Adds the token to the cache. It is cached for the length set in <see cref="OAuthToken.Expires"/> value.
        /// </summary>
        /// <param name="cacheKey">The unique cache key</param>
        /// <param name="token">The token to cache</param>
        protected virtual void AddTokenToCache(string cacheKey, OAuthToken token)
        {
            var cacheEntryOptions = new MemoryCacheEntryOptions().SetAbsoluteExpiration(token.Expires);

            memoryCache.Set(cacheKey, token, cacheEntryOptions);
        }
    }
}
