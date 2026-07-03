using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Auth;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.EasyApply;
using Ph.Ats.WorkdayDirect.Rest;
using Ph.Ats.WorkdayDirect.Services.Mocks;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.Ats.WorkdayDirect.Services
{
    public class IntegrationChecksService : IIntegrationInfoService
    {
        private readonly WorkdayConfig config;
        private readonly IWorkdayAuthService workdayAuthService;
        private readonly IWorkdayRecruitingService recruitingService;
        private readonly IWorkdayHumanResourcesService humanResourcesService;
        private readonly IWorkdayIntegrationsService integrationsService;
        private readonly IQuestionnaireService questionnaireService;
        private readonly IJobPostingSupplementaryService jobPostingSupplementaryService;
        private readonly IWorkdayApplicationService applicationService;
        private readonly IServiceProvider serviceProvider;
        private readonly FeaturesConfig featureConfig;
        private readonly HttpClient wsdlClient;
        private readonly IWorkdayRestClient restClient;

        public IntegrationChecksService(IOptions<WorkdayConfig> config, IWorkdayAuthService workdayAuthService, IWorkdayRecruitingService recruitingService, IWorkdayHumanResourcesService humanResourcesService, IWorkdayIntegrationsService integrationsService,
            IQuestionnaireService questionnaireService, IJobPostingSupplementaryService jobPostingSupplementaryService, IHttpClientFactory httpClientFactory, IOptions<FeaturesConfig> featureConfig, IWorkdayApplicationService applicationService, IServiceProvider serviceProvider, IWorkdayRestClient restClient)
        {
            this.config = config.Value;
            this.workdayAuthService = workdayAuthService ?? throw new ArgumentNullException(nameof(workdayAuthService));
            this.recruitingService = recruitingService ?? throw new ArgumentNullException(nameof(recruitingService));
            this.humanResourcesService = humanResourcesService ?? throw new ArgumentNullException(nameof(humanResourcesService));
            this.integrationsService = integrationsService ?? throw new ArgumentNullException(nameof(integrationsService));
            this.questionnaireService = questionnaireService ?? throw new ArgumentNullException(nameof(questionnaireService));
            this.jobPostingSupplementaryService = jobPostingSupplementaryService ?? throw new ArgumentNullException(nameof(jobPostingSupplementaryService));
            this.applicationService = applicationService;
            this.serviceProvider = serviceProvider;
            this.featureConfig = featureConfig.Value;
            this.wsdlClient = httpClientFactory.CreateClient("WSDL Client");
            this.restClient = restClient;
        }

        public bool SupportsIntegrationChecks => true;

        public async Task<List<IntegrationCheck>> GetIntegrationChecksAsync()
        {
            var checks = new List<IntegrationCheck>
            {
                // 1. Global Checks (Run once, independent of language)
                CheckFormsProvider(),
                CheckFormsEnabled(),
                CheckHowManyLanguagesConfigured(), // Updated name
                CheckClientId(config.Auth),        // Moved here
                CheckClientSecret(config.Auth),    // Moved here
                CheckApplicationService(),
                CheckGenericApplicationRegistrations(this.serviceProvider),
                CheckSoapBaseEndpoint(),
                CheckClusterAndTenant()
            };

            var wsdlChecks = new List<Task<IntegrationCheck>>
            {
                WsdlCheckAsync("Recruiting",      config.Endpoints.RecruitingEndpoint),
                WsdlCheckAsync("Human Resources", config.Endpoints.HumanResourcesEndpoint),
                WsdlCheckAsync("Integrations",    config.Endpoints.IntegrationsEndpoint)
            };
            checks.AddRange(await Task.WhenAll(wsdlChecks));

            // 2. Per-Language Checks (Loop through every configured language refresh token)
            var clientChecks = new List<Task<IntegrationCheck>>();

            // UPDATED: Iterate through RefreshTokens instead of Clients
            foreach (var kvp in config.RefreshTokens)
            {
                string langCode = kvp.Key;
                string refreshToken = kvp.Value;

                // Config Sanity Checks
                checks.Add(CheckRefreshToken(langCode, refreshToken));

                // Async Data/Auth Checks
                clientChecks.Add(CheckTokenRetrievalAsync(langCode));
                clientChecks.Add(CheckRecruitingServiceAsync(langCode));
                clientChecks.Add(CheckHRLocationsServiceAsync(langCode));
                clientChecks.Add(CheckHRJobFamiliesServiceAsync(langCode));
                clientChecks.Add(CheckIntegrationsServiceAsync(langCode));
                clientChecks.Add(CheckRestPersonCountriesAsync(langCode));
                clientChecks.Add(CheckQuestionnaireReportAsync(langCode));
                clientChecks.Add(CheckJobPostingSupplementaryReportAsync(langCode));
            }

            clientChecks.Add(CheckSourceExists(config.DefaultLanguageCode));
            clientChecks.Add(CheckRecuitmentStageExists(config.DefaultLanguageCode));

            var completedClientChecks = await Task.WhenAll(clientChecks);
            checks.AddRange(completedClientChecks);

            return checks;
        }

        #region Private Helper Methods for Integration Checks

        // --- Per-Client Config Checks ---

        private static IntegrationCheck CheckClientId(WorkdayAuth auth)
        {
            var check = new IntegrationCheck { Name = "Shared OAuth Client ID", Description = "Checks if the shared OAuth Client ID is set." };
            if (string.IsNullOrWhiteSpace(auth?.ClientId))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "Client ID is not set.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = "Set: " + StringHelper.RedactString(auth.ClientId, 8);
            }
            return check;
        }

        private static IntegrationCheck CheckClientSecret(WorkdayAuth auth)
        {
            var check = new IntegrationCheck { Name = "Shared OAuth Client Secret", Description = "Checks if the shared OAuth Client Secret is set." };
            if (string.IsNullOrWhiteSpace(auth?.ClientSecret))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "Client Secret is not set.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = "Set: " + StringHelper.RedactString(auth.ClientSecret, 8);
            }
            return check;
        }

        // UPDATED to just take the raw string token
        private static IntegrationCheck CheckRefreshToken(string lang, string refreshToken)
        {
            var check = new IntegrationCheck { Name = $"OAuth Refresh Token [{lang}]", Description = "Checks if the OAuth Refresh Token is set." };
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "Refresh Token is not set.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = "Set: " + StringHelper.RedactString(refreshToken, 8);
            }
            return check;
        }

        // --- Global Config Checks ---

        private IntegrationCheck CheckFormsProvider()
        {
            var check = new IntegrationCheck { Name = "Forms Provider", Description = "Checks if the Workday forms provider configured" };
            if (featureConfig.ApplicationFormProvider != ApplicationFormProvider.Workday)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"The forms provider has been set as {featureConfig.ApplicationFormProvider} but expected {ApplicationFormProvider.Workday}.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Correctly configured as {ApplicationFormProvider.Workday}";
            }
            return check;
        }

        private IntegrationCheck CheckFormsEnabled()
        {
            var check = new IntegrationCheck { Name = "Forms Enabled", Description = "Checks if application forms feature is enabled" };
            if (!featureConfig.ApplicationForms)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Application forms are not enabled.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Enabled correctly.";
            }
            return check;
        }

        private IntegrationCheck CheckApplicationService()
        {
            var check = new IntegrationCheck { Name = "Application Service", Description = "Checks if the correct application service configured" };

            if (this.applicationService is MockWorkdayApplicationService)
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = $"Set to Mock service {typeof(MockWorkdayApplicationService)} - ONLY use this for testing.";
            }
            else if (this.applicationService is ApplicationService)
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Correctly set to {typeof(ApplicationService)}";
            }
            else
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Set to unknown service";
            }
            return check;
        }

        private static IntegrationCheck CheckGenericApplicationRegistrations(IServiceProvider services)
        {
            var check = new IntegrationCheck
            {
                Name = "Generic Application Pipeline",
                Description = "Verifies the Workday generic application adapter and source are registered correctly"
            };

            var adapters = services.GetServices<IApplicationProviderAdapter>().ToList();
            var sources = services.GetServices<IApplicationFormSource>().ToList();
            var hasAdapter = adapters.Any(x => x is WorkdayDirectApplicationProviderAdapter);
            var hasSource = sources.Any(x => x.Provider == ApplicationFormProvider.Workday);

            if (hasAdapter && hasSource)
            {
                check.Status = IntegrationStatus.Success;
                check.Message = "Workday generic adapter and form source are registered.";
                return check;
            }

            if (!hasAdapter && !hasSource)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "Workday generic adapter and form source are both missing.";
                return check;
            }

            check.Status = IntegrationStatus.Error;
            check.Message = !hasAdapter
                ? "The Workday generic application adapter is not registered."
                : "The Workday application form source is not registered.";
            return check;
        }

        private IntegrationCheck CheckSoapBaseEndpoint()
        {
            var check = new IntegrationCheck { Name = "SOAP Base Endpoint", Description = "Checks if the root SOAP endpoint is set." };
            var soapBase = config.Endpoints?.SoapBase;

            if (soapBase == null || !soapBase.IsAbsoluteUri)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "Not set.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = "Set: " + soapBase.ToString();
            }
            return check;
        }

        private IntegrationCheck CheckClusterAndTenant()
        {
            var check = new IntegrationCheck { Name = "Cluster & Tenant", Description = "Checks if ClusterBase and Tenant are configured." };
            if (config.Endpoints?.ServiceBase is null || string.IsNullOrWhiteSpace(config.Endpoints?.Tenant))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "Not configured.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Cluster: {config.Endpoints.ServiceBase} | Tenant: {config.Endpoints.Tenant}";
            }
            return check;
        }

        private IntegrationCheck CheckHowManyLanguagesConfigured()
        {
            IntegrationCheck check = new()
            {
                Name = "Configured Languages (Tokens)",
                Description = "Checks available mapped languages via Refresh Tokens",
                Status = IntegrationStatus.Success,
                Message = $"Found {config.RefreshTokens.Count} Language(s) configured: {string.Join(", ", config.RefreshTokens.Keys)}"
            };

            if (config.RefreshTokens.Count == 0)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "Found 0 Configured Refresh Tokens. Please add at least one language map.";
            }

            return check;
        }

        // --- Asynchronous Per-Client Checks ---

        private async Task<IntegrationCheck> CheckTokenRetrievalAsync(string langCode)
        {
            var check = new IntegrationCheck { Name = $"OAuth Token [{langCode}]", Description = "Checks if an OAuth access token can be retrieved." };
            try
            {
                // PASS LANG CODE
                string token = await workdayAuthService.GetAccessTokenAsync(langCode);
                if (!string.IsNullOrWhiteSpace(token))
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = "Success.";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = "Returned empty token.";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Failed: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckRecruitingServiceAsync(string langCode)
        {
            var check = new IntegrationCheck { Name = $"Recruiting Service [{langCode}]", Description = "Checks if we can receive requisitions." };
            try
            {
                // NOTE: Ensure your Service Wrapper accepts langCode and passes it to MakeRequestAsync
                var response = await recruitingService.GetRequisitionsCheckAsync(langCode);

                if (response != null && response.Count > 0)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Retrieved requisitions.";
                }
                else
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = "Connected but received no requisitions.";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Error: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckHRLocationsServiceAsync(string langCode)
        {
            var check = new IntegrationCheck { Name = $"HR Location Service [{langCode}]", Description = $"Checks if we can receive locations for {langCode}" };
            try
            {
                var response = await humanResourcesService.GetAllLocationsCheckAsync(langCode);
                if (response != null && response.Count > 0)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Retrieved locations.";
                }
                else
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = "Connected but received no locations.";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Error: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckHRJobFamiliesServiceAsync(string langCode)
        {
            var check = new IntegrationCheck { Name = $"HR Job Family Service [{langCode}]", Description = $"Checks if we can receive job family groups from {langCode}" };
            try
            {
                var response = await humanResourcesService.GetJobFamilyGroupsCheckAsync(langCode);
                if (response != null && response.Count > 0)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Retrieved job family groups.";
                }
                else
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = "Connected but received no job families.";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Error: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckIntegrationsServiceAsync(string langCode)
        {
            var check = new IntegrationCheck { Name = $"Integrations Service [{langCode}]", Description = "Checks if we can receive references." };
            try
            {
                var response = await integrationsService.GetReferenceCheckAsync("Job_Requisition_Status_ID", langCode);
                if (response != null && response.Count > 0)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Retrieved references.";
                }
                else
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = "Connected but received no references.";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Error: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckQuestionnaireReportAsync(string langCode)
        {
            var check = new IntegrationCheck { Name = $"Questionnaire RaaS [{langCode}]", Description = "Checks if we can receive questions." };
            try
            {
                var response = await questionnaireService.GetQuestionnairesReportAsync(langCode);
                if (response != null && response.Questionnaires.Count > 0)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Retrieved {response.Questionnaires.Count} questionnaires.";
                }
                else
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = "Received no questionnaires.";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Error: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckJobPostingSupplementaryReportAsync(string langCode)
        {
            var check = new IntegrationCheck
            {
                Name = $"Job Posting Supplementary RaaS [{langCode}]",
                Description = "Checks the optional job posting supplementary RaaS report."
            };

            // Optional feature: if the report endpoint isn't configured we report Info, not Error.
            if (config.Endpoints.Raas.JobPostingSupplementaryReport is null)
            {
                check.Status = IntegrationStatus.Info;
                check.Message = "Not configured (optional). Set Endpoints:Raas:JobPostingSupplementaryReport to enable supplementary job enrichment.";
                return check;
            }

            try
            {
                var response = await jobPostingSupplementaryService.GetReportAsync(langCode, useCache: false);
                if (response != null && response.Entries.Count > 0)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Retrieved {response.Entries.Count} supplementary entries.";
                }
                else
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = "Connected but received no supplementary entries.";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Error: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckRestPersonCountriesAsync(string langCode)
        {
            var check = new IntegrationCheck
            {
                Name = $"REST: person/countries [{langCode}]",
                Description = "Checks if the person API is reachable."
            };

            var personBase = config.Endpoints.PersonApiBase;
            if (personBase is null)
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = "REST 'person' service is not configured.";
                return check;
            }

            var endpoint = new Uri(personBase, "countries");
            try
            {
                // Ensure RestClient supports passing languageCode via options, similar to SoapClient
                var resp = await restClient.GetJson<object>(endpoint, new Dictionary<string, string?> { ["limit"] = "1" }, langCode);

                if (resp.Success && resp.HasData)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Reachable (HTTP {(int)resp.StatusCode}).";
                }
                else if (resp.StatusCode == HttpStatusCode.OK && !resp.HasData)
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = $"HTTP 200 but no data parsed.";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Failed: {(int)resp.StatusCode} {resp.StatusCode}.";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception: {ex.Message}";
            }

            return check;
        }

        // --- Domain Checks (using default or passed lang) ---

        private async Task<IntegrationCheck> CheckRecuitmentStageExists(string langCode)
        {
            string? stage = config.Apply.InitialRecruitingStage;
            var check = new IntegrationCheck { Name = "Recruiting Stage Check", Description = "Checks if the recruiting stage exists" };

            if (string.IsNullOrEmpty(stage))
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = "Not set in config.";
                return check;
            }

            try
            {
                var reference = await integrationsService.GetDefaultRecruitingStageAsync(langCode);

                if (reference == null)
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Stage '{stage}' not found.";
                }
                else if (reference.DataDescriptor?.Equals(stage, StringComparison.OrdinalIgnoreCase) == true || reference.DataId.Equals(stage, StringComparison.OrdinalIgnoreCase))
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Found: {reference}";
                }
                else
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = $"Stage '{stage}' not found, falling back to default: {reference}";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Error: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckSourceExists(string langCode)
        {
            string? source = config.Apply.SourceMapping.DefaultSource;
            var check = new IntegrationCheck { Name = "Source Check", Description = "Checks if the Source exists" };

            if (string.IsNullOrEmpty(source))
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = "Not set in config.";
                return check;
            }

            try
            {
                var reference = await integrationsService.GetApplicantSourceAsync(langCode);

                if (reference == null)
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Source '{source}' not found.";
                }
                else
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Found: {reference}";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Error: {ex.Message}";
            }
            return check;
        }

        // --- WSDL Check (Global) ---

        private async Task<IntegrationCheck> WsdlCheckAsync(string service, Uri endpoint)
        {
            var check = new IntegrationCheck { Name = $"{service} WSDL", Description = $"Checks {service} WSDL accessibility." };
            var wsdlEndpoint = new Uri(endpoint.AbsoluteUri + "?wsdl");

            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                using var request = new HttpRequestMessage(HttpMethod.Head, wsdlEndpoint);

                // WSDL checks usually don't need auth, or use basic auth. 
                // If they need the Bearer token, we might need to pick a valid token from a default client.

                HttpResponseMessage response = await wsdlClient.SendAsync(request, cts.Token);
                response.EnsureSuccessStatusCode();

                check.Status = IntegrationStatus.Success;
                check.Message = $"Accessible at {wsdlEndpoint}";
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Failed: {ex.Message}";
            }
            return check;
        }

        #endregion

        #region Integration JSON Not Supported

        public bool SupportsIntegrationJson => false;

        public Task<string> GetCustomFieldsJsonAsync() => throw new NotImplementedException();

        public Task<string> GetIntegrationJsonAsync() => throw new NotImplementedException();

        #endregion
    }
}
