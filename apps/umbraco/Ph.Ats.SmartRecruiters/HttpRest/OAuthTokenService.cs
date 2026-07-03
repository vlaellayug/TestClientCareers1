using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Ph.Ats.SmartRecruiters.Models.Json;
using Ph.BasePackage.Models;
using Ph.Rest;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SmartRecruiters.HttpRest
{
    /// <summary>
    /// Service to get an OAuth authorisation token from SmartRecruiters using the Client Credential flow
    /// See the second part of the docs at https://developers.smartrecruiters.com/docs/oauth-20
    /// </summary>
    /// <remarks>
    /// The service caches the token for it's lifetime so it can be reused for subsequent calls
    /// </remarks>
    public sealed class OAuthTokenService : OAuthTokenServiceBase
    {
        private readonly IOptions<SmartConfig> config;
        private readonly ILogger logger;
        private readonly IImportHubClientService hubClientService;

        private const string TokenCacheKey = "SmartRecruiters.OauthToken";
        private static readonly Uri oauthTokenUrl = new Uri("https://www.smartrecruiters.com/identity/oauth/token"); // endpoint for token requests

        public OAuthTokenService(IMemoryCache memoryCache, IOptions<SmartConfig> dataSourceConfig, ILogger<OAuthTokenService> logger, IImportHubClientService hubClientService) : base(memoryCache)
        {
            config = dataSourceConfig ?? throw new ArgumentNullException(nameof(dataSourceConfig));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
        }

        /// <summary>
        /// Gets the SmartRecruiters Oauth authorisation token, using caching
        /// </summary>
        /// <param name="client">The HTTP client</param>
        /// <returns>A token instance</returns>
        public override async Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.Now;

            OAuthToken? token = GetCachedAuthToken(TokenCacheKey, now);

            if (token == null)
            {
                token = new OAuthToken();

                var requestParameters = new Dictionary<string, string>()
                {
                    { "grant_type", "client_credentials" },
                    { "client_id", config.Value.ClientId },
                    { "client_secret", config.Value.ClientSecret }
                };

                var request = new HttpRequestMessage(HttpMethod.Post, oauthTokenUrl)
                {
                    Content = new FormUrlEncodedContent(requestParameters)
                };

                using (HttpResponseMessage response = await client.SendAsync(request, cancellationToken))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync(cancellationToken);
                        var tokenResponse = JsonConvert.DeserializeObject<AccessTokenResponse>(json);

                        if (tokenResponse != null && tokenResponse.AccessToken != null)
                        {
                            token.Token = tokenResponse.AccessToken;
                            token.StatusCode = (int)response.StatusCode;
                        }

                        token.DateCreated = now;

                        if (tokenResponse != null && token.IsValid)
                        {
                            token.Expires = now.AddSeconds(tokenResponse.ExpiresIn - 60);
                            AddTokenToCache(TokenCacheKey, token);
                            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"OAuth: Retrieved a new auth token from SmartRecruiters that expires in {tokenResponse.ExpiresIn} seconds at {token.Expires}"), logger);
                        }
                        else
                        {
                            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Warning, $"OAuth: The auth token retrieved is invalid - response: {response.StatusCode} {response.ReasonPhrase}"), logger);
                        }
                    }
                    else
                    {
                        await hubClientService.LiveLogAsync(new AlertModel(AlertType.Warning, $"OAuth: Could not retrieve SmartRecruiters OAuth Token for Client ID {config.Value.ClientId} - server returned {response.StatusCode} {response.ReasonPhrase}"), logger);
                    }

                    if (token.StatusCode == 0)
                    {
                        token.StatusCode = (int)response.StatusCode;
                        token.Message = response.ReasonPhrase;
                    }
                }
            }

            return token ?? new OAuthToken();
        }
    }
}
