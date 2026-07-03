using System.Net.Mime;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Icims.Models;
using Ph.Rest;

namespace Ph.Ats.Icims.HttpRest
{
    /// <summary>
    /// Service to get an OAuth client-credentials access token from iCIMS.
    /// </summary>
    /// <remarks>
    /// POSTs a JSON body to <see cref="IcimsOAuthConfig.OAuthUrl"/> with
    /// <c>client_id</c>, <c>client_secret</c>, <c>audience</c> and <c>grant_type=client_credentials</c>.
    /// The returned bearer token is cached for its lifetime (less a safety margin) and reused for subsequent calls.
    /// </remarks>
    public sealed class IcimsOAuthTokenService : OAuthTokenServiceBase
    {
        private readonly IOptions<IcimsConfig> config;
        private readonly ILogger<IcimsOAuthTokenService> logger;
        private static readonly SemaphoreSlim _tokenSemaphore = new(1, 1);

        private string GetCacheKey() => $"HD:IcimsOAuthIntegrationToken:{config.Value.CustomerId}:{config.Value.OAuth.ClientId}";

        public IcimsOAuthTokenService(IMemoryCache memoryCache, IOptions<IcimsConfig> config, ILogger<IcimsOAuthTokenService> logger)
            : base(memoryCache)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public override async Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.Now;
            var cacheKey = GetCacheKey();
            OAuthToken? token = GetCachedAuthToken(cacheKey, now);

            if (token != null)
            {
                return token;
            }

            await _tokenSemaphore.WaitAsync(cancellationToken);
            try
            {
                token = GetCachedAuthToken(cacheKey, now);
                if (token != null)
                {
                    return token;
                }

                token = new OAuthToken();
                var oauth = config.Value.OAuth;

                if (string.IsNullOrWhiteSpace(oauth.OAuthUrl))
                {
                    token.Message = "Icims OAuth: OAuthUrl is not configured";
                    logger.LogError("Icims OAuth: OAuthUrl is not configured");
                    return token;
                }

                var payload = new
                {
                    client_id = oauth.ClientId,
                    client_secret = oauth.ClientSecret,
                    audience = oauth.Audience,
                    grant_type = oauth.GrantType,
                };

                var json = JsonSerializer.Serialize(payload);
                using var request = new HttpRequestMessage(HttpMethod.Post, oauth.OAuthUrl)
                {
                    Content = new StringContent(json, Encoding.UTF8, MediaTypeNames.Application.Json),
                };

                using var response = await client.SendAsync(request, cancellationToken);

                token.StatusCode = (int)response.StatusCode;
                token.DateCreated = now;

                if (response.IsSuccessStatusCode)
                {
                    using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    var tokenResponse = await JsonSerializer.DeserializeAsync<AccessTokenResponse>(stream, cancellationToken: cancellationToken);

                    if (tokenResponse != null && !string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
                    {
                        token.Token = tokenResponse.AccessToken;

                        // Subtract 2 minutes (120 seconds) for network/clock skew safety
                        var lifetimeSeconds = (tokenResponse.ExpiresIn ?? 86400) - 120;
                        if (lifetimeSeconds < 60)
                        {
                            lifetimeSeconds = 60;
                        }
                        token.Expires = now.AddSeconds(lifetimeSeconds);

                        if (token.IsValid)
                        {
                            AddTokenToCache(cacheKey, token);
                            logger.LogInformation("Icims OAuth: retrieved new access token for client {ClientId} (expires in {ExpiresIn}s)", oauth.ClientId, tokenResponse.ExpiresIn);
                        }
                    }
                    else
                    {
                        token.Message = "Icims OAuth: token response did not contain an access_token";
                        logger.LogError("Icims OAuth: token response did not contain an access_token for client {ClientId}", oauth.ClientId);
                    }
                }
                else
                {
                    var errorBody = response.Content != null ? await response.Content.ReadAsStringAsync(cancellationToken) : string.Empty;
                    token.Message = !string.IsNullOrWhiteSpace(errorBody) ? errorBody : response.ReasonPhrase;

                    logger.LogError("Icims OAuth: could not retrieve token for client {ClientId} - server returned {StatusCode} {StatusReason}: {Body}",
                        oauth.ClientId,
                        response.StatusCode,
                        response.ReasonPhrase,
                        errorBody);
                }

                return token;
            }
            finally
            {
                _tokenSemaphore.Release();
            }
        }
    }
}
