using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.Beamery.Api.Models;
using Ph.Rest;
using Umbraco.Cms.Core.Cache;

namespace Ph.Beamery.Api.HttpRest
{
    /// <summary>
    /// Service to get an authorisation token from Beamery
    /// </summary>
    public class BeameryTokenService : ITokenService
    {
        private readonly AppCaches appCaches;
        private readonly IOptions<BeameryConfig> config;

        private const string TokenCacheKey = "Beamery.TokenApi";

        public BeameryTokenService(AppCaches appCaches, IOptions<BeameryConfig> beameryConfig)
        {
            this.appCaches = appCaches ?? throw new ArgumentNullException(nameof(appCaches));
            this.config = beameryConfig ?? throw new ArgumentNullException(nameof(beameryConfig));
        }

        /// <summary>
        /// Gets the Beamery authorisation token, using caching
        /// </summary>
        /// <param name="client">The HTTP client</param>
        /// <returns>A token instance</returns>
        /// <remarks>
        /// Attempts to retrieve the token from memory cache. 
        /// If it doesn't exist then a basic auth HTTP request is made using the username/password to get a new token, which is then stored.
        /// </remarks>
        public async Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.Now;

            BeameryAuthToken? token = GetCachedAuthToken(TokenCacheKey, now);

            if (token == null)
            {
                token = new BeameryAuthToken();

                string base64Credentials = Base64Encode(this.config.Value.Username + ":" + this.config.Value.Password);

                var uri = this.config.Value.ApiBaseUri.Append("auth");
                var request = new HttpRequestMessage(HttpMethod.Get, uri);
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", base64Credentials);

                using (HttpResponseMessage response = await client.SendAsync(request, cancellationToken))
                {
                    string json = await response.Content.ReadAsStringAsync(cancellationToken);
                    var tokenResponse = JsonSerializer.Deserialize<BeameryTokenResponse>(json);

                    if (tokenResponse != null && tokenResponse.Token != null)
                    {
                        token.Token = tokenResponse.Token;
                        token.StatusCode = (int)response.StatusCode;
                    }

                    token.DateCreated = now;


                    if (tokenResponse != null && token.IsValid)
                    {
                        token.Expires = now.AddMinutes(30);
                        AddTokenToCache(TokenCacheKey, token);
                    }


                    if (token.StatusCode == 0)
                    {
                        token.StatusCode = (int)response.StatusCode;
                        token.Message = response.ReasonPhrase;
                    }
                }
            }

            return token ?? new BeameryAuthToken();
        }

        /// <summary>
        /// Adds the token to the passed request headers
        /// </summary>
        /// <param name="headers">The headers to add to</param>
        /// <param name="token">The token to add</param>
        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            headers.Add("Authorization", token.Token);
        }

        private static string Base64Encode(string plainText)
        {
            var plainTextBytes = Encoding.UTF8.GetBytes(plainText);
            return Convert.ToBase64String(plainTextBytes);
        }

        /// <summary>
        /// Gets the BeameryAuthToken token from a cache, if available
        /// </summary>
        /// <param name="cacheKey">The unique cache key</param>
        /// <param name="now">The current date/time offset</param>
        /// <returns>The token if cached and valid; otherwise null</returns>
        private BeameryAuthToken? GetCachedAuthToken(string cacheKey, DateTimeOffset now)
        {
            var cache = this.appCaches.RuntimeCache;

            if (cache.TryGetItemFromCache<BeameryAuthToken>(cacheKey, out BeameryAuthToken? token))
            {
                if (token != null && token.IsValid && now < token.Expires)
                {
                    return token;
                }
                else
                {
                    cache.RemoveFromUmbracoCache(cacheKey);
                }
            }

            return null;
        }

        private void AddTokenToCache(string cacheKey, BeameryAuthToken token)
        {
            var cache = this.appCaches.RuntimeCache;
            cache.AddToCache<BeameryAuthToken>(cacheKey, token, 30);
        }
    }
}
