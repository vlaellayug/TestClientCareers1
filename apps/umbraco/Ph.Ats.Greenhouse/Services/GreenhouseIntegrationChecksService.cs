using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;

namespace Ph.Ats.Greenhouse.Services
{
    /// <summary>
    /// Used to run integration checks against the Greenhouse JobBoard API to validate configuration and connectivity.
    /// This is used in a dashboard in the backoffice to help validate the configuration.
    /// </summary>
    public sealed class GreenhouseIntegrationChecksService : IIntegrationInfoService
    {
        private readonly IOptions<FeaturesConfig> featureConfig;
        private readonly IOptions<GreenhouseConfig> config;
        private readonly IGreenhouseJobBoardService greenhouseJobBoardService;

        public GreenhouseIntegrationChecksService(IOptions<FeaturesConfig> featureConfig, IOptions<GreenhouseConfig> config, IGreenhouseJobBoardService greenhouseJobBoardService)
        {
            this.featureConfig = featureConfig;
            this.config = config;
            this.greenhouseJobBoardService = greenhouseJobBoardService;
        }

        public bool SupportsIntegrationChecks => true;

        public async Task<List<IntegrationCheck>> GetIntegrationChecksAsync()
        {
            var checks = new List<IntegrationCheck>
            {
                // 1. quick checks
                CheckMapOffices(),
                CheckFormsEnabled(),
                CheckApiKeyConfigured(),
            };

            // 2. async checks

            var asyncChecksToRun = new List<Task<IntegrationCheck>>
            {
                CheckBoardDetailslAsync(),
                CheckJobsRetrievalAsync(),
            };


            var completedAsyncChecks = await Task.WhenAll(asyncChecksToRun);
            checks.InsertRange(0, completedAsyncChecks);

            return checks;
        }

        // --- Synchronous (Fast) Checks ---

        private IntegrationCheck CheckFormsEnabled()
        {
            var check = new IntegrationCheck { Name = "Forms Enabled", Description = "Checks if application forms feature is enabled." };
            if (!featureConfig.Value.ApplicationForms)
            {
                check.Status = IntegrationStatus.Info;
                check.Message = $"Application forms are not enabled. Please check Features config if this is a requirement.";
            }
            else
            {
                if (featureConfig.Value.ApplicationFormProvider != ApplicationFormProvider.Greenhouse)
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Application forms have been enabled but the forms provider has been set as {featureConfig.Value.ApplicationFormProvider} but expected {ApplicationFormProvider.Greenhouse}. Please check Features config if you intend to use this.";
                }
                else
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Application forms have been enabled and the provider has been correctly configured as {ApplicationFormProvider.Greenhouse}. Disable this if you don't want inline applications.";
                }
            }
            return check;
        }

        private IntegrationCheck CheckMapOffices()
        {
            var check = new IntegrationCheck { Name = "Map Offices", Description = "Checks if locations use offices or the location field" };
            if (config.Value.MapOffices)
            {
                check.Status = IntegrationStatus.Info;
                check.Message = $"Offices will be used as the primary location.";
            }
            else
            {
                check.Status = IntegrationStatus.Info;
                check.Message = $"Offices are not mapped - uses the standard location field.";
            }
            return check;
        }

        private IntegrationCheck CheckApiKeyConfigured()
        {
            var check = new IntegrationCheck { Name = "API Key", Description = "Checks if a jobboard API key has been configured." };

            if (featureConfig.Value.ApplicationForms == false)
            {
                check.Status = IntegrationStatus.Info;
                check.Message = "Application forms are not enabled so no API key is required.";
                return check;
            }

            if (string.IsNullOrEmpty(config.Value.ApiKey))
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = $"No API key configured (this is required for application form). Please check Greenhouse config.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"An API key has been configured - {StringHelper.RedactString(config.Value.ApiKey, 8)} - (this does not guarantee it will work!)";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckJobsRetrievalAsync()
        {
            var check = new IntegrationCheck { Name = "Jobs Retrieval", Description = "Checks if we are able to return job content from JobBoard" };
            try
            {
                var response = await greenhouseJobBoardService.GetAllJobs(content: false);

                if (response.Success)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Successfully retrieved {response.Model?.Jobs?.Count() ?? 0} jobs from Greenhouse JobBoard API.";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Error retrieving jobs from Greenhouse: {response.ErrorMessage}";
                }

            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception raised retrieving jobs from Greenhouse: {ex.Message}";
            }
            return check;
        }

        private async Task<IntegrationCheck> CheckBoardDetailslAsync()
        {
            var check = new IntegrationCheck { Name = "Board Details", Description = "Checks the job board name we are using." };
            try
            {
                var response = await greenhouseJobBoardService.GetBoardDetails();

                if (response.Success)
                {
                    check.Status = IntegrationStatus.Info;
                    check.Message = $"The Greenhouse board name is configured as '{response.Model.Name}' using endpoint {config.Value.ApiBaseUri}";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Error retrieving board details from Greenhouse: {response.ErrorMessage}";
                }

            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception raised getting board details from Greenhouse: {ex.Message}";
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
