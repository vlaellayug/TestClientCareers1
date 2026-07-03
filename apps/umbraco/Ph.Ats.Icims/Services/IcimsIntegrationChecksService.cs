using Microsoft.Extensions.Options;
using Ph.Ats.Icims.HttpRest;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;

namespace Ph.Ats.Icims.Services
{
    /// <summary>
    /// Runs basic connectivity and configuration checks against the iCIMS ATS to
    /// validate the integration. Surfaced in a back-office dashboard to help
    /// diagnose iCIMS setup (CustomerId, OAuth client-credentials, portal access).
    /// </summary>
    public sealed class IcimsIntegrationChecksService : IIntegrationInfoService
    {
        private readonly IOptions<IcimsConfig> config;
        private readonly IOptions<FeaturesConfig> featureConfig;
        private readonly IIcimsJobBoardService jobBoardService;
        private readonly IcimsOAuthTokenService tokenService;
        private readonly HttpClient httpClient;

        public IcimsIntegrationChecksService(
            IOptions<IcimsConfig> config,
            IOptions<FeaturesConfig> featureConfig,
            IIcimsJobBoardService jobBoardService,
            IcimsOAuthTokenService tokenService,
            IHttpClientFactory httpClientFactory)
        {
            this.config = config;
            this.featureConfig = featureConfig;
            this.jobBoardService = jobBoardService;
            this.tokenService = tokenService;
            this.httpClient = httpClientFactory.CreateClient("IcimsIntegrationCheck");
        }

        public bool SupportsIntegrationChecks => true;

        public async Task<List<IntegrationCheck>> GetIntegrationChecksAsync()
        {
            var checks = new List<IntegrationCheck>
            {
                CheckCustomerId(),
                CheckApiBaseUri(),
                CheckOAuthUrl(),
                CheckClientId(),
                CheckClientSecret(),
                CheckAudience(),
                CheckPortal(),
                CheckFormsEnabled(),
            };

            var hasMinimumOAuthConfig =
                !string.IsNullOrWhiteSpace(config.Value.OAuth.ClientId)
                && !string.IsNullOrWhiteSpace(config.Value.OAuth.ClientSecret)
                && !string.IsNullOrWhiteSpace(config.Value.OAuth.OAuthUrl);

            if (hasMinimumOAuthConfig)
            {
                var asyncChecks = new List<Task<IntegrationCheck>>
                {
                    CheckOAuthTokenAsync(),
                    CheckJobSearchAsync(),
                };

                var completed = await Task.WhenAll(asyncChecks);
                checks.AddRange(completed);
            }

            return checks;
        }

        // --- Synchronous (config) checks ---

        private IntegrationCheck CheckCustomerId()
        {
            var check = new IntegrationCheck { Name = "Customer ID", Description = "Checks if the iCIMS CustomerId has been configured." };
            if (string.IsNullOrWhiteSpace(config.Value.CustomerId))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "No CustomerId configured. Please set Icims:CustomerId.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"CustomerId is configured as {config.Value.CustomerId}.";
            }
            return check;
        }

        private IntegrationCheck CheckApiBaseUri()
        {
            var check = new IntegrationCheck { Name = "API Base URI", Description = "Checks the derived iCIMS API base URI." };
            try
            {
                var uri = config.Value.ApiBaseUri;
                if (!uri.IsAbsoluteUri)
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = "API Base URI is not a valid absolute URI.";
                }
                else
                {
                    check.Status = IntegrationStatus.Success;
                    var source = string.IsNullOrWhiteSpace(config.Value.ApiBaseUriOverride) ? "derived from CustomerId" : "from Icims:ApiBaseUriOverride";
                    check.Message = $"Set ({source}): {uri}";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Could not resolve API Base URI: {ex.Message}";
            }
            return check;
        }

        private IntegrationCheck CheckOAuthUrl()
        {
            var check = new IntegrationCheck { Name = "OAuth Token URL", Description = "Checks if the OAuth token endpoint is configured." };
            if (string.IsNullOrWhiteSpace(config.Value.OAuth.OAuthUrl))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "No OAuth token URL configured. Please set Icims:OAuth:OAuthUrl.";
            }
            else if (!Uri.TryCreate(config.Value.OAuth.OAuthUrl, UriKind.Absolute, out _))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"OAuth token URL is not a valid absolute URI: {config.Value.OAuth.OAuthUrl}";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"OAuth token URL is configured as {config.Value.OAuth.OAuthUrl}.";
            }
            return check;
        }

        private IntegrationCheck CheckClientId()
        {
            var check = new IntegrationCheck { Name = "OAuth Client ID", Description = "Checks if the iCIMS OAuth client id has been configured." };
            if (string.IsNullOrWhiteSpace(config.Value.OAuth.ClientId))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "No client id configured. Please set Icims:OAuth:ClientId.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Client id is configured ({StringHelper.RedactString(config.Value.OAuth.ClientId, 4)}).";
            }
            return check;
        }

        private IntegrationCheck CheckClientSecret()
        {
            var check = new IntegrationCheck { Name = "OAuth Client Secret", Description = "Checks if the iCIMS OAuth client secret has been configured." };
            if (string.IsNullOrWhiteSpace(config.Value.OAuth.ClientSecret))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "No client secret configured. Please set Icims:OAuth:ClientSecret.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"A client secret has been configured - {StringHelper.RedactString(config.Value.OAuth.ClientSecret, 4)} - (this does not guarantee it will work!)";
            }
            return check;
        }

        private IntegrationCheck CheckAudience()
        {
            var check = new IntegrationCheck { Name = "OAuth Audience", Description = "Checks if the iCIMS OAuth audience is configured." };
            if (string.IsNullOrWhiteSpace(config.Value.OAuth.Audience))
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = "No audience configured. iCIMS expects an audience claim - token requests will likely fail.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Audience is configured as {config.Value.OAuth.Audience}.";
            }
            return check;
        }

        private IntegrationCheck CheckPortal()
        {
            var check = new IntegrationCheck { Name = "Portal", Description = "Checks if the iCIMS portal slug has been configured." };
            if (string.IsNullOrWhiteSpace(config.Value.Portal))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "No portal slug configured. Please set Icims:Portal (defaults to 'Careers').";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Portal slug is configured as {config.Value.Portal}.";
            }
            return check;
        }

        private IntegrationCheck CheckFormsEnabled()
        {
            var check = new IntegrationCheck { Name = "Forms Enabled", Description = "Checks if application forms feature is enabled." };
            if (!featureConfig.Value.ApplicationForms)
            {
                check.Status = IntegrationStatus.Info;
                check.Message = "Application forms are not enabled. iCIMS Easy Apply is not yet implemented, so this is expected.";
            }
            else
            {
                if (featureConfig.Value.ApplicationFormProvider != ApplicationFormProvider.Icims)
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Application forms have been enabled but the forms provider has been set as {featureConfig.Value.ApplicationFormProvider} but expected {ApplicationFormProvider.Icims}. Please check Features config.";
                }
                else
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = $"Application forms have been enabled with provider {ApplicationFormProvider.Icims}, but iCIMS Easy Apply is not yet implemented - submissions will fail.";
                }
            }
            return check;
        }

        // --- Async (live) checks ---

        private async Task<IntegrationCheck> CheckOAuthTokenAsync()
        {
            var check = new IntegrationCheck { Name = "OAuth Token", Description = "Requests an OAuth client-credentials access token from iCIMS." };
            try
            {
                var token = await tokenService.GetAuthToken(httpClient);

                if (token is OAuthToken oauthToken && oauthToken.IsValid)
                {
                    var ttl = oauthToken.Expires - DateTimeOffset.Now;
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"iCIMS issued an access token (expires in ~{Math.Max(0, (int)ttl.TotalSeconds)}s).";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    var detail = (token as OAuthToken)?.Message;
                    check.Message = string.IsNullOrWhiteSpace(detail)
                        ? "iCIMS did not return a valid access token. Verify CustomerId, ClientId, ClientSecret and Audience."
                        : $"iCIMS did not return a valid access token: {StringHelper.RedactString(detail, 200)}";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception raised requesting an iCIMS access token: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckJobSearchAsync()
        {
            var check = new IntegrationCheck { Name = "Job Search", Description = $"Lists jobs from the iCIMS '{config.Value.Portal}' portal." };
            try
            {
                var response = await jobBoardService.GetJobSearchResults();

                if (response.Success)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Successfully listed {response.Model?.Count ?? 0} jobs from portal '{config.Value.Portal}'.";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Error listing jobs from iCIMS: HTTP {(int)response.StatusCode}. {response.ErrorMessage}";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception raised listing jobs from iCIMS: {ex.Message}";
            }
            return check;
        }

        #region Integration JSON Not Supported

        public bool SupportsIntegrationJson => false;

        public Task<string> GetCustomFieldsJsonAsync() => throw new NotImplementedException();

        public Task<string> GetIntegrationJsonAsync() => throw new NotImplementedException();

        #endregion Integration JSON Not Supported
    }
}
