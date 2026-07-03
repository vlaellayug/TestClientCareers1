using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.HttpRest;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Service for checking SuccessFactors integration configuration and connectivity.
    /// </summary>
    public class SuccessFactorsIntegrationChecksService : IIntegrationInfoService
    {
        private readonly SuccessFactorsConfig config;
        private readonly ITokenService tokenService;
        private readonly SuccessFactorsRestClient restClient;
        private readonly ISuccessFactorsSamlAssertionService successFactorsSamlAssertionService;
        private readonly HttpClient httpClient;

        public SuccessFactorsIntegrationChecksService(IOptions<SuccessFactorsConfig> config, ITokenService tokenService, SuccessFactorsRestClient restClient, IHttpClientFactory httpClientFactory, ISuccessFactorsSamlAssertionService successFactorsSamlAssertionService)
        {
            this.config = config.Value;
            this.tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.successFactorsSamlAssertionService = successFactorsSamlAssertionService;

            // Generic client for raw token verification endpoint calls
            this.httpClient = httpClientFactory.CreateClient("SuccessFactorsIntegrationCheck");
        }

        #region IIntegrationInfoService Properties

        public bool SupportsIntegrationChecks => true;
        public bool SupportsIntegrationJson => false;

        public Task<string> GetIntegrationJsonAsync() => throw new NotImplementedException();

        public Task<string> GetCustomFieldsJsonAsync() => throw new NotImplementedException();

        #endregion

        public async Task<List<IntegrationCheck>> GetIntegrationChecksAsync()
        {
            var checks = new List<IntegrationCheck>
            {
                CheckApiBaseUri(),
                CheckAuthTypeConfig()
            };

            checks.AddRange(CheckSpecificAuthConfiguration());

            var asyncChecks = new List<Task<IntegrationCheck>>();

            if (config.AuthType != SapAuthType.NotSet)
            {
                // 1. Run the general connectivity and OData ping
                asyncChecks.Add(CheckTokenAndConnectivityAsync());

                // 2. If OAuth, also run the specific SAP Token Validation endpoint check
                if (config.AuthType == SapAuthType.OAuth)
                {
                    asyncChecks.Add(Task.Run(async () =>
                    {
                        var token = await tokenService.GetAuthToken(httpClient);
                        return await ValidateOAuthTokenWithSapAsync(token);
                    }));
                }
            }

            checks.AddRange(await Task.WhenAll(asyncChecks));
            return checks;
        }

        #region Private Helper Methods for Integration Checks

        // --- Config Checks ---

        private IntegrationCheck CheckApiBaseUri()
        {
            var check = new IntegrationCheck { Name = "API Base URI", Description = "Checks if the OData API Base URI is set and absolute." };

            if (config.ApiBaseUri == null || !config.ApiBaseUri.IsAbsoluteUri)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "API Base URI is missing or not a valid absolute URI.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Set: {config.ApiBaseUri}";
            }

            return check;
        }

        private IntegrationCheck CheckAuthTypeConfig()
        {
            var check = new IntegrationCheck { Name = "Authentication Type", Description = "Checks the configured AuthType." };

            if (config.AuthType == SapAuthType.NotSet)
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = "AuthType is NotSet. API requests will fail.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Configured as: {config.AuthType}";
            }

            return check;
        }

        private List<IntegrationCheck> CheckSpecificAuthConfiguration()
        {
            var checks = new List<IntegrationCheck>();

            switch (config.AuthType)
            {
                case SapAuthType.ApiKey:
                    checks.Add(CreateConfigCheck("API Key", config.ApiKeyAuth?.ApiKey, isSecret: true));
                    break;

                case SapAuthType.BasicAuth:
                    checks.Add(CreateConfigCheck("Basic Auth Username", config.BasicAuth?.Username));
                    checks.Add(CreateConfigCheck("Basic Auth Password", config.BasicAuth?.Password, isSecret: true));
                    break;

                case SapAuthType.OAuth:
                    checks.Add(CreateConfigCheck("OAuth Company ID", config.OAuth?.CompanyId));
                    checks.Add(CreateConfigCheck("OAuth Client ID", config.OAuth?.ClientId, isSecret: true));

                    if (string.IsNullOrWhiteSpace(config.OAuth?.SamlAssertion))
                    {
                        if (!string.IsNullOrWhiteSpace(config.OAuth?.CertificatePemSettingKey))
                        {
                            checks.Add(CreateConfigCheck("OAuth Cert PEM Setting Key", config.OAuth.CertificatePemSettingKey));
                        }
                        else
                        {
                            checks.Add(CreateConfigCheck("OAuth Cert PEM Path", config.OAuth?.CertificatePemPath));
                        }

                        checks.Add(CreateConfigCheck("OAuth Cert Password", config.OAuth?.CertificatePassword, isSecret: true));
                        checks.Add(CreateConfigCheck("OAuth Assertion Issuer", config.OAuth?.AssertionIssuer));
                        checks.Add(CreateConfigCheck("OAuth Assertion Subject Name ID", config.OAuth?.AssertionSubjectNameId, isSecret: true));
                        checks.Add(CreateConfigCheck("OAuth Assertion Audience", config.OAuth?.AssertionAudience));
                    }
                    else
                    {
                        checks.Add(new IntegrationCheck
                        {
                            Name = "OAuth Static SAML Assertion",
                            Status = IntegrationStatus.Info,
                            Description = "Using a pre-generated static SAML assertion.",
                            Message = "Set."
                        });
                    }
                    break;

                case SapAuthType.OIDC:
                    checks.Add(CreateConfigCheck("OIDC Client ID", config.OIDCAuth?.ClientId));
                    checks.Add(CreateConfigCheck("OIDC Client Secret", config.OIDCAuth?.ClientSecret, isSecret: true));
                    break;
            }

            return checks;
        }

        private static IntegrationCheck CreateConfigCheck(string name, string? value, bool isSecret = false)
        {
            var check = new IntegrationCheck { Name = name, Description = $"Checks if {name} is configured." };
            if (string.IsNullOrWhiteSpace(value))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "Not set.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = isSecret ? $"Set: {StringHelper.RedactString(value, 4)}" : $"Set: {value}";
            }
            return check;
        }

        // --- Asynchronous API Checks ---

        private async Task<IntegrationCheck> CheckTokenAndConnectivityAsync()
        {
            var check = new IntegrationCheck
            {
                Name = $"OData API Connectivity ({config.AuthType})",
                Description = "Tests fetching a single JobRequisition to verify OData permissions."
            };

            try
            {
                // 1. Get Token
                var token = await tokenService.GetAuthToken(httpClient) as OAuthToken;

                if (token == null || !token.IsValid)
                {
                    check.Status = IntegrationStatus.Error;
                    var failureDetail = token?.Message;

                    // Re-use your JSON parsing logic here to extract errorMessage if present
                    if (!string.IsNullOrEmpty(failureDetail) && failureDetail.StartsWith('{'))
                    {
                        try
                        {
                            using var doc = JsonDocument.Parse(failureDetail);
                            if (doc.RootElement.TryGetProperty("errorMessage", out var msg))
                                failureDetail = msg.GetString();
                        }
                        catch { }
                    }

                    check.Message = $"Token retrieval failed: {failureDetail}";
                    return check;
                }

                // 2. OData API Ping
                var apiResponse = await restClient.Get<object>("JobRequisition?$top=1");

                if (apiResponse.Success)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Successfully connected to JobRequisition OData API endpoint";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"API connection failed: HTTP {(int)apiResponse.StatusCode}. {apiResponse.ErrorMessage}";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception: {ex.Message}";
            }

            return check;
        }

        /// <summary>
        /// Specific check for SAP SuccessFactors OAuth to call the token validity endpoint.
        /// See: https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/viewing-validity-of-access-token
        /// </summary>
        private async Task<IntegrationCheck> ValidateOAuthTokenWithSapAsync(IAccessToken token)
        {
            var check = new IntegrationCheck { Name = "OAuth Token SAP Validation", Description = "Calls the SAP /oauth/validate endpoint to verify token validity." };

            try
            {
                // The token generation endpoint is /oauth/token, but the validation endpoint is /oauth/validate.
                // We extract the base domain (e.g., https://apisalesdemo8.successfactors.com) and append the correct path.
                var tokenUri = GetTokenUri();
                var validateUri = new Uri(tokenUri.GetLeftPart(UriPartial.Authority) + "/oauth/validate");

                // For validity check, we send a GET request to /oauth/validate with the Bearer token
                var request = new HttpRequestMessage(HttpMethod.Get, validateUri);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

                var response = await httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);

                    var root = doc.RootElement;
                    var expiresIn = root.TryGetProperty("expires_in", out var expProp) ? expProp.GetInt32().ToString() : "Unknown";

                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Token is valid. SAP reports ExpiresIn: {expiresIn}s";
                }
                else
                {
                    // If it fails, read the error message (it might be HTML or JSON)
                    var error = await response.Content.ReadAsStringAsync();
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"SAP rejected token validity check. HTTP {(int)response.StatusCode}. Details: {StringHelper.RedactString(error, 200)}"; // Truncated to avoid massive HTML dumps
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = $"Could not verify token validity with SAP endpoint. Exception: {ex.Message}";
            }

            return check;
        }

        private Uri GetTokenUri()
        {
            return config.OAuth?.GetResolvedTokenUri(config.ApiBaseUri) ?? new Uri(config.ApiBaseUri, "/oauth/token");
        }

        #endregion
    }
}
