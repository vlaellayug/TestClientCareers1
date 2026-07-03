using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;

namespace Ph.Ats.Ashby.Services
{
    /// <summary>
    /// Used to run integration checks against the Ashby ATS API to validate configuration and connectivity.
    /// Surfaced in a back-office dashboard to help diagnose Ashby setup.
    /// </summary>
    public sealed class AshbyIntegrationChecksService : IIntegrationInfoService
    {
        private readonly IOptions<FeaturesConfig> featureConfig;
        private readonly IOptions<AshbyConfig> config;
        private readonly IAshbyJobBoardService jobBoardService;
        private readonly IConfiguration configuration;

        public AshbyIntegrationChecksService(IOptions<FeaturesConfig> featureConfig, IOptions<AshbyConfig> config, IAshbyJobBoardService jobBoardService, IConfiguration configuration)
        {
            this.featureConfig = featureConfig;
            this.config = config;
            this.jobBoardService = jobBoardService;
            this.configuration = configuration;
        }

        public bool SupportsIntegrationChecks => true;

        public async Task<List<IntegrationCheck>> GetIntegrationChecksAsync()
        {
            var checks = new List<IntegrationCheck>
            {
                CheckApiBaseUri(),
                CheckApiKeyConfigured(),
                CheckFormsEnabled(),
                CheckDryRunMode(),
                CheckSummarySkipMode(),
            };

            var asyncChecksToRun = new List<Task<IntegrationCheck>>
            {
                CheckApiKeyAsync(),
                CheckJobPostingsRetrievalAsync(),
            };

            var completedAsyncChecks = await Task.WhenAll(asyncChecksToRun);
            checks.InsertRange(0, completedAsyncChecks);

            return checks;
        }

        // --- Synchronous (Fast) Checks ---

        private IntegrationCheck CheckApiBaseUri()
        {
            var check = new IntegrationCheck { Name = "API Base URI", Description = "Checks if the Ashby API base URI has been configured." };
            if (config.Value.ApiBaseUri.IsEmpty())
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "No Ashby API base URI configured. Please set Ashby:ApiBaseUri.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Ashby API base URI is configured as {config.Value.ApiBaseUri}.";
            }
            return check;
        }

        private IntegrationCheck CheckApiKeyConfigured()
        {
            var check = new IntegrationCheck { Name = "API Key", Description = "Checks if an Ashby API key has been configured." };
            if (string.IsNullOrEmpty(config.Value.ApiKey))
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = "No API key configured. Ashby uses Basic auth on every request, so job import and application forms will both fail without one.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"An API key has been configured - {StringHelper.RedactString(config.Value.ApiKey, 8)} - (this does not guarantee it will work!)";
            }
            return check;
        }

        private IntegrationCheck CheckFormsEnabled()
        {
            var check = new IntegrationCheck { Name = "Forms Enabled", Description = "Checks if application forms feature is enabled." };
            if (!featureConfig.Value.ApplicationForms)
            {
                check.Status = IntegrationStatus.Info;
                check.Message = "Application forms are not enabled. Please check Features config if this is a requirement.";
            }
            else
            {
                if (featureConfig.Value.ApplicationFormProvider != ApplicationFormProvider.Ashby)
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Application forms have been enabled but the forms provider has been set as {featureConfig.Value.ApplicationFormProvider} but expected {ApplicationFormProvider.Ashby}. Please check Features config if you intend to use this.";
                }
                else
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Application forms have been enabled and the provider has been correctly configured as {ApplicationFormProvider.Ashby}. Disable this if you don't want inline applications.";
                }
            }
            return check;
        }

        private IntegrationCheck CheckDryRunMode()
        {
            var check = new IntegrationCheck { Name = "Dry Run Mode", Description = "Checks whether Ashby application submissions are being suppressed." };
            if (config.Value.DryRunSubmissions)
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = "Ashby:DryRunSubmissions is true. Application submissions will be suppressed in non-Production environments. The flag is ignored in Production.";
            }
            else
            {
                check.Status = IntegrationStatus.Info;
                check.Message = "Dry run mode is disabled. Application submissions will be sent to Ashby.";
            }
            return check;
        }

        private IntegrationCheck CheckSummarySkipMode()
        {
            var enabled = configuration.GetValue("Import:EnableFastImport", true);
            var check = new IntegrationCheck
            {
                Name = "Two-Pass Fast Import",
                Description = "Reports whether the summary-skip optimisation is enabled for Ashby imports.",
                Status = IntegrationStatus.Info,
                Message = enabled
                    ? "Import:EnableFastImport is enabled. Ashby imports may use the fast two-pass shortcut when the run mode and refresh window allow it."
                    : "Import:EnableFastImport is disabled. Ashby imports will always fetch full job details and then hash-compare before writing.",
            };

            return check;
        }

        // --- Asynchronous Checks ---

        private async Task<IntegrationCheck> CheckApiKeyAsync()
        {
            var check = new IntegrationCheck { Name = "API Key Validation", Description = "Checks if the configured Ashby API key is accepted by the Ashby API." };
            try
            {
                var response = await jobBoardService.GetApiKeyInfo();

                if (response.Success)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = "Ashby accepted the configured API key (apiKey.info).";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Ashby rejected the configured API key or the key lacks apiKeysRead permission: {response.ErrorMessage}";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception raised validating the Ashby API key: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckJobPostingsRetrievalAsync()
        {
            var check = new IntegrationCheck { Name = "Job Postings Retrieval", Description = "Checks if we are able to list job postings from the Ashby API." };
            try
            {
                var response = await jobBoardService.GetJobPostingsList();

                if (response.Success)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Successfully retrieved {response.Model?.Count ?? 0} job postings from Ashby (jobPosting.list).";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Error retrieving job postings from Ashby: {response.ErrorMessage}";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception raised retrieving job postings from Ashby: {ex.Message}";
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
