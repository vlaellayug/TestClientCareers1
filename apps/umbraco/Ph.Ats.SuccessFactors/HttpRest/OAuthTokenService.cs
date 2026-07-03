using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.Models;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.Rest;
using Ph.SignalR;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SuccessFactors.HttpRest
{
    /// <summary>
    /// Service to get an OAuth authorisation token from SucccessFactors
    /// </summary>
    /// <remarks>
    /// See https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/authentication-using-oauth-2-0
    /// The service caches the token for it's lifetime so it can be reused for subsequent calls
    /// </remarks>
    public class OAuthTokenService : OAuthTokenServiceBase
    {
        private readonly IOptions<SuccessFactorsConfig> config;
        private readonly ILogger logger;
        private readonly IImportHubClientService hubClientService;
        private readonly ISuccessFactorsSamlAssertionService samlAssertionService;
        private static readonly SemaphoreSlim _tokenSemaphore = new(1, 1);

        private string GetCacheKey() => $"HD:SuccessFactorsOAuthIntegrationToken:{config.Value.OAuth.CompanyId}:{config.Value.OAuth.ClientId}";

        public OAuthTokenService(IMemoryCache memoryCache, IOptions<SuccessFactorsConfig> dataSourceConfig, ILogger<OAuthTokenService> logger, IImportHubClientService hubClientService, ISuccessFactorsSamlAssertionService samlAssertionService) : base(memoryCache)
        {
            config = dataSourceConfig ?? throw new ArgumentNullException(nameof(dataSourceConfig));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
            this.samlAssertionService = samlAssertionService ?? throw new ArgumentNullException(nameof(samlAssertionService));
        }

        /// <summary>
        /// Gets the SuccessFactors Oauth authorisation token, using caching
        /// </summary>
        /// <param name="client">The HTTP client</param>
        /// <returns>A token instance</returns>
        public override async Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.Now;
            OAuthToken? token = GetCachedAuthToken(GetCacheKey(), now);

            if (token == null)
            {
                await _tokenSemaphore.WaitAsync(cancellationToken);
                try
                {
                    // Double-check the cache inside the lock in case another thread just populated it
                    token = GetCachedAuthToken(GetCacheKey(), now);
                    if (token == null)
                    {
                        token = new OAuthToken();
                        var tokenUri = GetTokenUri();
                        var samlAssertion = await GetSamlAssertionAsync(tokenUri, cancellationToken);
                        LogOAuthDebugContext(tokenUri, samlAssertion);
                        var assertionBase64 = Base64Encode(samlAssertion);

                        var requestParameters = new Dictionary<string, string>()
                        {
                            { "company_id", config.Value.OAuth.CompanyId },
                            { "grant_type", config.Value.OAuth.GrantType },
                            { "client_id", config.Value.OAuth.ClientId },
                            { "assertion", assertionBase64 }
                        };

                        var request = new HttpRequestMessage(HttpMethod.Post, tokenUri)
                        {
                            Content = new FormUrlEncodedContent(requestParameters)
                        };

                        using (HttpResponseMessage response = await client.SendAsync(request, cancellationToken))
                        {
                            if (response.IsSuccessStatusCode)
                            {
                                // Read from stream for performance
                                using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                                var tokenResponse = await JsonSerializer.DeserializeAsync<AccessTokenResponse>(stream, cancellationToken: cancellationToken);

                                if (tokenResponse != null && !string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
                                {
                                    token.Token = tokenResponse.AccessToken;
                                    token.StatusCode = (int)response.StatusCode;
                                }

                                token.DateCreated = now;

                                if (tokenResponse != null && token.IsValid)
                                {
                                    if (tokenResponse.ExpiresIn != null && tokenResponse.ExpiresIn > 0)
                                    {
                                        // Subtract 2 minutes (120 seconds) for network/clock skew safety
                                        token.Expires = now.AddSeconds(tokenResponse.ExpiresIn.Value - 120);
                                    }
                                    else
                                    {
                                        token.Expires = now.AddSeconds(86312 - 120);
                                    }

                                    AddTokenToCache(GetCacheKey(), token);
                                    await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, $"OAuth: Retrieved a new auth token: {token.Token[..10]}... from {config.Value.ServiceName} for Client Id {config.Value.OAuth.ClientId}"), logger);
                                }
                                else
                                {
                                    // We consumed the stream, so serialize what we parsed to see what was missing
                                    string parsedJson = JsonSerializer.Serialize(tokenResponse);
                                    await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, $"OAuth: The auth token retrieved is invalid - response: {response.StatusCode} {response.ReasonPhrase}, Parsed Payload: {parsedJson}"), logger);
                                }
                            }
                            else
                            {
                                // Read the actual error body from SAP
                                string errorJson = string.Empty;
                                if (response.Content != null)
                                {
                                    errorJson = await response.Content.ReadAsStringAsync(cancellationToken);
                                }

                                // Capture the specific error for the UI/Integration check
                                token.Message = !string.IsNullOrWhiteSpace(errorJson) ? errorJson : response.ReasonPhrase;

                                logger.LogError("OAuth: Could not retrieve {service} OAuth Token for Client ID {client}, assertion mode {assertionMode}, subject {subject}, recipient {recipient}, audience {audience} - server returned {statuscode} {statusreason} with message: {errorJson}",
                                    config.Value.ServiceName,
                                    config.Value.OAuth.ClientId,
                                    GetAssertionMode(),
                                    config.Value.OAuth.AssertionSubjectNameId,
                                    GetAssertionRecipient(),
                                    config.Value.OAuth.AssertionAudience,
                                    response.StatusCode,
                                    response.ReasonPhrase,
                                    errorJson);

                                await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, $"OAuth: Error - {token.Message}"), logger);
                            }

                            token.StatusCode = (int)response.StatusCode;
                        }
                    }
                }
                finally
                {
                    _tokenSemaphore.Release();
                }
            }
            return token ?? new OAuthToken();
        }

        private void LogOAuthDebugContext(Uri tokenUri, string samlAssertion)
        {
            var oauth = config.Value.OAuth;
            var debugInfo = samlAssertionService.GetDebugInfo(tokenUri);

            // Use the resolver to show exactly what was used for the assertion recipient
            var resolvedRecipient = oauth.GetResolvedAssertionRecipient(config.Value.ApiBaseUri);

            logger.LogInformation("OAuth debug: tokenUri={TokenUri}, assertionMode={AssertionMode}, companyId={CompanyId}, clientId={ClientId}, issuer={Issuer}, subject={Subject}, audience={Audience}, recipient={Recipient}, nameIdFormat={NameIdFormat}, lifetimeMinutes={LifetimeMinutes}, clockSkewMinutes={ClockSkewMinutes}, certificatePemPath={CertificatePemPath}, assertionLength={AssertionLength}",
                tokenUri, // This is already the resolved URI passed into the method
                debugInfo.UsesStaticAssertion ? "static" : "generated",
                oauth.CompanyId,
                oauth.ClientId,
                debugInfo.Issuer,
                debugInfo.SubjectNameId,
                debugInfo.Audience,
                resolvedRecipient, // Updated to use the smart resolver
                debugInfo.NameIdFormat,
                debugInfo.LifetimeMinutes,
                debugInfo.ClockSkewMinutes,
                debugInfo.CertificatePemPath,
                samlAssertion.Length);

            logger.LogDebug("OAuth debug: generated assertion preview {AssertionPreview}", StringHelper.RedactString(samlAssertion, 120));
        }

        private string GetAssertionMode()
        {
            return string.IsNullOrWhiteSpace(config.Value.OAuth.SamlAssertion) ? "generated" : "static";
        }

        private string GetAssertionRecipient()
        {
            return config.Value.OAuth.GetResolvedAssertionRecipient(config.Value.ApiBaseUri);
        }

        private async Task<string> GetSamlAssertionAsync(Uri tokenUri, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(config.Value.OAuth.SamlAssertion))
            {
                return config.Value.OAuth.SamlAssertion;
            }

            var saml = await samlAssertionService.GenerateAssertionAsync(tokenUri, cancellationToken);

            return saml;
        }

        private Uri GetTokenUri()
        {
            return config.Value.OAuth.GetResolvedTokenUri(config.Value.ApiBaseUri);
        }

        private static string Base64Encode(string assertion)
        {
            return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(assertion));
        }
    }
}
