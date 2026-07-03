using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;

namespace Ph.Ats.SmartRecruiters.Services
{
    /// <summary>
    /// Integration checks for SmartRecruiters Jobs Service
    /// </summary>
    public sealed class JobsServiceIntegrationChecks : IIntegrationInfoService
    {
        private readonly IOptions<FeaturesConfig> featureConfig;
        private readonly IOptions<SmartConfig> config;
        private readonly JobsService jobsService;
        private readonly ITokenService tokenService;
        private readonly IHttpClientFactory httpClientFactory;

        public JobsServiceIntegrationChecks(IOptions<FeaturesConfig> featureConfig, IOptions<SmartConfig> config, JobsService jobsService, ITokenService tokenService, IHttpClientFactory httpClientFactory)
        {
            this.featureConfig = featureConfig;
            this.config = config;
            this.jobsService = jobsService;
            this.tokenService = tokenService;
            this.httpClientFactory = httpClientFactory;
        }

        public bool SupportsIntegrationChecks => true;

        public async Task<List<IntegrationCheck>> GetIntegrationChecksAsync()
        {
            var checks = new List<IntegrationCheck>
            {
                // 1. quick checks
                CheckService(),
                CheckFormsDisabled(),
                CheckAuthenticationService(),
            };

            // 2. async checks
            var asyncChecksToRun = new List<Task<IntegrationCheck>>
            {
                CheckOauthTokenRetrievalAsync(),
                CheckJobsRetrievalAsync(),
            };

            var completedAsyncChecks = await Task.WhenAll(asyncChecksToRun);
            checks.InsertRange(0, completedAsyncChecks);

            return checks;
        }

        // --- Synchronous (Fast) Checks ---

        private IntegrationCheck CheckFormsDisabled()
        {
            var check = new IntegrationCheck { Name = "Forms Disabled", Description = "Checks if application forms feature is disabled." };
            if (featureConfig.Value.ApplicationForms)
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = $"Application forms are enabled but not supported for SmartRecruiters. You should disable in config.";
            }
            else
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"Application forms are correctly disabled as they are not supported for SmartRecruiters.";
            }
            return check;
        }

        private static IntegrationCheck CheckService()
        {
            var check = new IntegrationCheck
            {
                Name = "API Service",
                Description = "Checks which API service has been configured.",
                Status = IntegrationStatus.Info,
                Message = $"The service is configured to use the SmartRecruiters Jobs API ({typeof(JobsService)}) to retrieve jobs."
            };

            return check;
        }

        private async Task<IntegrationCheck> CheckJobsRetrievalAsync()
        {
            var check = new IntegrationCheck { Name = "Jobs Retrieval", Description = "Checks if we are able to return job content from Jobs API Service" };
            try
            {
                var response = await jobsService.GetJobsList(1);

                if (response.Success)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Successfully retrieved jobs from SmartRecruiters Jobs API. The service reports {response.Model.TotalFound} jobs available.";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Error retrieving jobs from SmartRecruiters Jobs API: {response.ErrorMessage}";
                }

            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception raised retrieving jobs from SmartRecruiters Jobs API: {ex.Message}";
            }
            return check;
        }

        private IntegrationCheck CheckAuthenticationService()
        {
            var check = new IntegrationCheck
            {
                Name = "Authentication Service",
                Description = "Checks which authentication service has been configured.",
                Status = IntegrationStatus.Info
            };

            if (this.tokenService is Ph.Ats.SmartRecruiters.HttpRest.OAuthTokenService)
            {
                check.Message = $"The token service is configured to use OAuth ({this.tokenService.GetType().FullName}).";
            }
            else if (this.tokenService is Ph.Ats.SmartRecruiters.HttpRest.ApiKeyTokenService)
            {
                check.Message = $"The token service is configured to use API Key ({this.tokenService.GetType().FullName}).";
            }
            else
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = $"The token service is of type {this.tokenService.GetType().FullName} which is unexpected.";
            }

            return check;
        }

        private async Task<IntegrationCheck> CheckOauthTokenRetrievalAsync()
        {
            var check = new IntegrationCheck
            {
                Name = "OAuth Token Retrieval",
                Description = "Checks if a valid OAuth token can be retrieved from SmartRecruiters."
            };

            // First, ensure we're even using the OAuth service. If not, this check is not applicable.
            if (this.tokenService is not Ph.Ats.SmartRecruiters.HttpRest.OAuthTokenService oauthService)
            {
                check.Status = IntegrationStatus.Info;
                check.Message = "Check skipped: The service is not configured to use OAuth authentication.";
                return check;
            }

            try
            {
                // Use the factory to create a client instance
                var client = httpClientFactory.CreateClient();
                var token = await oauthService.GetAuthToken(client);

                if (token.IsValid)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = "Successfully retrieved a valid OAuth token from SmartRecruiters.";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Failed to retrieve a valid OAuth token.";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"An exception occurred while trying to retrieve an OAuth token: {ex.Message}";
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
