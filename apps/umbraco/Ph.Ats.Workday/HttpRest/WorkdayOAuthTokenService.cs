using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.Workday.Models.Json;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.Rest;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Ats.Workday.HttpRest
{
    /// <summary>
    /// Service to get an OAuth authorisation token from Workday using the Integrations Authorization Code Grant flow
    /// </summary>
    /// <remarks>
    /// The service caches the token for it's lifetime so it can be reused for subsequent calls
    /// </remarks>
    public sealed class WorkdayOAuthTokenService : OAuthTokenServiceBase
    {
        private readonly IOptions<WorkdayAtsConfig> config;
        private readonly ILogger logger;
        private readonly IImportHubClientService hubClientService;

        private const string WorkdayTokenCacheKey = "WorkdayOAuthIntegrationToken";

        public WorkdayOAuthTokenService(IMemoryCache memoryCache, IOptions<WorkdayAtsConfig> dataSourceConfig, ILogger<WorkdayOAuthTokenService> logger, IImportHubClientService hubClientService) : base(memoryCache)
        {
            config = dataSourceConfig ?? throw new ArgumentNullException(nameof(dataSourceConfig));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
        }

        /// <summary>
        /// Gets the Workday Oauth authorisation token, using caching
        /// </summary>
        /// <param name="client">The HTTP client</param>
        /// <returns>A token instance</returns>
        public override async Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.Now;

            OAuthToken? token = GetCachedAuthToken(WorkdayTokenCacheKey, now);

            if (token == null)
            {
                token = new OAuthToken();

                var requestParameters = new Dictionary<string, string>()
                {
                    { "grant_type", "refresh_token" },
                    { "client_id", config.Value.ClientId },
                    { "client_secret", config.Value.ClientSecret },
                    { "refresh_token", config.Value.RefreshToken }
                };

                // Parse JobReportUrl to extract ApiBaseUri and TokenPath dynamically
                Uri? apiBaseUri = null;
                string? tokenPath = string.Empty;

                if (!string.IsNullOrEmpty(config.Value.JobReportUrl))
                {
                    // Example JobReportUrl: https://impl-services1.wd12.myworkday.com/ccx/service/customreport2/salesforce60/PhCreative-ISU/CR-Career_Site-PhCreative
                    // We want: ApiBaseUri = https://impl-services1.wd12.myworkday.com/ccx
                    //          TokenPath = oauth2/{tenant}/token, where tenant = salesforce60

                    if (Uri.TryCreate(config.Value.JobReportUrl, UriKind.Absolute, out var jobReportUri))
                    {                    
                        // Find tenant as the 3rd from last segment in the path
                        var segments = jobReportUri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                        if (segments.Length >= 3)
                        {
                            // ApiBaseUri: scheme://host/ccx
                            apiBaseUri = new Uri($"{jobReportUri.Scheme}://{jobReportUri.Host}/ccx");

                            // Tenant is the 3rd from last segment
                            string tenant = segments[^3];
                            tokenPath = $"oauth2/{tenant}/token";
                        }
                    }
                }

                // Compose the tokenUri
                if (apiBaseUri == null || string.IsNullOrEmpty(tokenPath))
                {
                    throw new InvalidOperationException("Unable to determine the Workday OAuth token endpoint. Ensure JobReportUrl is set and valid in the configuration.");
                }

                var tokenUri = apiBaseUri.Append(tokenPath);                    

                var request = new HttpRequestMessage(HttpMethod.Post, tokenUri)
                {
                    Content = new FormUrlEncodedContent(requestParameters)
                };

                using (HttpResponseMessage response = await client.SendAsync(request, cancellationToken))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync(cancellationToken);
                        var tokenResponse = JsonSerializer.Deserialize<AccessTokenResponse>(json);

                        if (tokenResponse != null && tokenResponse.AccessToken != null)
                        {
                            token.Token = tokenResponse.AccessToken;
                            token.StatusCode = (int)response.StatusCode;
                        }

                        token.DateCreated = now;

                        if (tokenResponse != null && token.IsValid)
                        {
                            token.Expires = now.AddSeconds(19 * 60);
                            AddTokenToCache(WorkdayTokenCacheKey, token);
                            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"OAuth: Retrieved a new auth token: {token.Token[..10]}... from {config.Value.ServiceName} for refresh token: {config.Value.RefreshToken[..10]}..."), logger);
                        }
                        else
                        {
                            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, $"OAuth: The auth token retrieved is invalid - response: {response.StatusCode} {response.ReasonPhrase}, JSON: {json}"), logger);
                        }
                    }
                    else
                    {
                        string json = string.Empty;

                        if (response.Content != null)
                        {
                            json = await response.Content.ReadAsStringAsync(cancellationToken);
                        }

                        logger.LogError("OAuth: Could not retrieve {service} OAuth Token for Client ID {client}, secret: {secret} - server returned {statuscode} {statusreason} with message: {json}", config.Value.ServiceName, config.Value.ClientId, StringHelper.RedactString(config.Value.ClientSecret, 8), response.StatusCode, response.ReasonPhrase, json);

                        await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, $"OAuth: Could not retrieve {config.Value.ServiceName} OAuth Token for Client ID {StringHelper.RedactString(config.Value.ClientId, 8)} - {response.ReasonPhrase} with message: {json}"), logger);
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
