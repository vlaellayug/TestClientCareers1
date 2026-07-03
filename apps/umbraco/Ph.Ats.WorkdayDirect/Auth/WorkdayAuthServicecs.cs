using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Soap.Models;

namespace Ph.Ats.WorkdayDirect.Auth
{
    /// <summary>
    /// Used to authenticate with Workday using OAuth 2
    /// </summary>
    public sealed class WorkdayAuthService(IHttpClientFactory httpClientFactory, IMemoryCache memoryCache, IOptions<WorkdayConfig> config, ILogger<WorkdayAuthService> logger) : IWorkdayAuthService
    {
        private const string TokenCachePrefix = "Happydance:Workday:Token";
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> TokenRefreshLocks = new();

        public async Task<string> GetAccessTokenAsync(string? languageCode, bool useCache = true, CancellationToken cancellationToken = default)
        {
            // Resolve the complete credentials for this language
            var credentials = config.Value.GetCredentialsFor(languageCode);

            // Generate a Cache Key unique to these credentials. 
            // We use the RefreshToken hash so that languages sharing a fallback token share the cache, but distinct tokens remain strictly separated.
            string cacheKey = $"{TokenCachePrefix}:{credentials.ClientId}:{credentials.RefreshToken.GetHashCode()}";

            if (useCache && memoryCache.TryGetValue<string>(cacheKey, out var cachedToken) && !string.IsNullOrWhiteSpace(cachedToken))
            {
                return cachedToken;
            }

            var refreshLock = TokenRefreshLocks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
            await refreshLock.WaitAsync(cancellationToken);

            try
            {
                if (useCache && memoryCache.TryGetValue<string>(cacheKey, out cachedToken) && !string.IsNullOrWhiteSpace(cachedToken))
                {
                    return cachedToken;
                }

                var (token, expiresAt) = await FetchTokenFromWorkdayAsync(credentials, cancellationToken);
                memoryCache.Set(cacheKey, token, expiresAt);

                logger.LogInformation("Workday access token refreshed for ClientId ending in ...{ClientIdSuffix} (Ctx: {Lang}). Expires {ExpiresAt} UTC",
                    credentials.ClientId[^4..], languageCode ?? "default", expiresAt);

                return token;
            }
            finally
            {
                refreshLock.Release();
            }
        }

        private async Task<(string Token, DateTime ExpiresAt)> FetchTokenFromWorkdayAsync(WorkdayClientCredentials credentials, CancellationToken cancellationToken)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, config.Value.Endpoints.OAuthTokenEndpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = credentials.GrantType,
                    ["refresh_token"] = credentials.RefreshToken,
                    ["client_id"] = credentials.ClientId,
                    ["client_secret"] = credentials.ClientSecret
                })
            };

            var tokenClient = httpClientFactory.CreateClient(WorkdayAuth.HttpClientName);
            var response = await tokenClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var details = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new WorkdayAuthException($"Error retrieving Workday token: {response.StatusCode} {details}");
            }

            var tokenResponse = await response.Content.ReadFromJsonAsync<WorkdayTokenResponse>(cancellationToken);

            if (string.IsNullOrEmpty(tokenResponse?.AccessToken))
                throw new WorkdayAuthException("Token response missing access token.");

            var expiresAt = tokenResponse.ExpiresIn.HasValue && tokenResponse.ExpiresIn.Value > 0
                ? DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn.Value - 30)
                : DateTime.UtcNow.Add(credentials.TokenExpiryTime).AddSeconds(-60);

            return (tokenResponse.AccessToken, expiresAt);
        }
    }
}
