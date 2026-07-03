using Microsoft.Extensions.Options;
using Ph.Ats.SmartRecruiters.HttpRest;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Rest;

namespace Ph.Ats.SmartRecruiters.Services
{
    /// <summary>
    /// Integration checks for SmartRecruiters Posting Service
    /// </summary>
    public sealed class PostingServiceInegrationChecks : IIntegrationInfoService
    {
        private readonly IOptions<FeaturesConfig> featureConfig;
        private readonly IOptions<SmartConfig> config;
        private readonly PostingService postingService;

        public PostingServiceInegrationChecks(IOptions<FeaturesConfig> featureConfig, IOptions<SmartConfig> config, PostingService postingService)
        {
            this.featureConfig = featureConfig;
            this.config = config;
            this.postingService = postingService;
        }

        public bool SupportsIntegrationChecks => true;

        public async Task<List<IntegrationCheck>> GetIntegrationChecksAsync()
        {
            var checks = new List<IntegrationCheck>
            {
                // 1. quick checks
                CheckService(),
                CheckIdentifier(),
                CheckFormsDisabled(),
            };

            // 2. async checks
            var asyncChecksToRun = new List<Task<IntegrationCheck>>
            {
                CheckJobsRetrievalAsync(),
            };

            var completedAsyncChecks = await Task.WhenAll(asyncChecksToRun);
            checks.InsertRange(0, completedAsyncChecks);

            return checks;
        }

        // --- Synchronous (Fast) Checks ---

        private IntegrationCheck CheckIdentifier()
        {
            var check = new IntegrationCheck { Name = "Company Identifier", Description = "Checks if company identfier set." };

            if (!string.IsNullOrEmpty(config.Value.CompanyIdentifier))
            {
                check.Status = IntegrationStatus.Success;
                check.Message = $"The company identifier has been set as '{config.Value.CompanyIdentifier}'";
            }
            else
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "No company identifier has been set in config. Please add one.";
            }
            return check;
        }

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
                Message = $"The service is configured to use the SmartRecruiters Posting API ({typeof(PostingService)}) to retrieve jobs."
            };

            return check;
        }

        private async Task<IntegrationCheck> CheckJobsRetrievalAsync()
        {
            var check = new IntegrationCheck { Name = "Jobs Retrieval", Description = "Checks if we are able to return job content from Posting Service" };
            try
            {
                var response = await postingService.GetPostingsList(1, 0);

                if (response.Success)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"Successfully retrieved jobs from SmartRecruiters Posting API. The service reports {response.Model.TotalFound} jobs available.";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Error retrieving jobs from SmartRecruiters Posting API: {response.ErrorMessage}";
                }

            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception raised retrieving jobs from SmartRecruiters Posting API: {ex.Message}";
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
