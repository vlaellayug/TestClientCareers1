using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;

namespace Ph.Ats.Workday.Services
{
    /// <summary>
    /// Performs a series of checks to validate that the application is properly configured to integrate with Workday, such as verifying that the RaaS report is accessible and credentials are valid. 
    /// This is run in the Vacancies dashboard and is used to proactively identify potential integration issues and provide guidance on how to resolve them.
    /// </summary>
    public abstract class WorkdayIntegrationCheckServiceBase : IIntegrationInfoService
    {
        protected readonly IOptions<FeaturesConfig> featureConfig;
        protected readonly IOptions<WorkdayAtsConfig> workdayConfig;
        protected readonly IWorkdayReportClient workdayReportClient;

        protected WorkdayIntegrationCheckServiceBase(IOptions<FeaturesConfig> featureConfig, IOptions<WorkdayAtsConfig> workdayConfig, IWorkdayReportClient workdayReportClient)
        {
            this.featureConfig = featureConfig ?? throw new ArgumentNullException(nameof(featureConfig));
            this.workdayConfig = workdayConfig ?? throw new ArgumentNullException(nameof(workdayConfig));
            this.workdayReportClient = workdayReportClient ?? throw new ArgumentNullException(nameof(workdayReportClient));
        }

        public bool SupportsIntegrationChecks => true;

        public async Task<List<IntegrationCheck>> GetIntegrationChecksAsync()
        {
            var checks = new List<IntegrationCheck>
            {
                CheckFormsDisabled(),
                CheckAuthenticationMethod()
            };

            var asyncChecks = new List<Task<IntegrationCheck>>
            {
                CheckReportExists()
            };

            asyncChecks.AddRange(this.GetAdditionalChecks());

            var completedAsyncChecks = await Task.WhenAll(asyncChecks);
            checks.InsertRange(0, completedAsyncChecks);

            return checks;
        }

        public bool SupportsIntegrationJson => false;

        public Task<string> GetCustomFieldsJsonAsync() => throw new NotImplementedException();

        public Task<string> GetIntegrationJsonAsync() => throw new NotImplementedException();

        protected virtual IEnumerable<Task<IntegrationCheck>> GetAdditionalChecks()
        {
            return [];
        }

        protected IntegrationCheck CheckFormsDisabled()
        {
            var check = new IntegrationCheck { Name = "Forms Disabled", Description = "Checks if application forms feature is disabled." };

            if (!featureConfig.Value.ApplicationForms)
            {
                check.Status = IntegrationStatus.Success;
                check.Message = "In site application forms are disabled, which is correct for standard Workday integration.";
            }
            else
            {
                check.Status = IntegrationStatus.Warning;
                check.Message = "Application forms have been enabled in Features config but are not usually supported for Workday. Please check.";
            }

            return check;
        }

        protected IntegrationCheck CheckAuthenticationMethod()
        {
            var check = new IntegrationCheck { Name = "Authentication", Description = "Checks authentication method." };

            if (workdayConfig.Value.GetAuthenticationMode() == WorkdayAuthenticationMode.OAuth)
            {
                if (workdayConfig.Value.HasOAuthCredentials())
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = "OAuth authentication is enabled and has values for Client ID, Client Secret and Refresh Token set.";
                }
                else
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = "OAuth authentication is enabled but ClientId, ClientSecret or RefreshToken appear to be missing or invalid. Please check.";
                }
            }
            else
            {
                if (workdayConfig.Value.HasBasicCredentials())
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = "Basic authentication is enabled and has values for Username and Password set.";
                }
                else
                {
                    check.Status = IntegrationStatus.Warning;
                    check.Message = "Basic authentication is enabled but Username or Password appear to be missing or invalid. Please check.";
                }
            }

            return check;
        }

        protected async Task<IntegrationCheck> CheckReportExists()
        {
            var check = new IntegrationCheck { Name = "RaaS Report", Description = "Checks if the RaaS report is accessible and we are authenticated." };

            try
            {
                var response = await workdayReportClient.ValidateReportEndpointAsync(CancellationToken.None);

                if (response.Success)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"{response.StatusReason}: The Workday RaaS report at {workdayConfig.Value.JobReportUrl} is accessible and authentication has succeeded.";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"{response.StatusReason}: The Workday RaaS report at {workdayConfig.Value.JobReportUrl} is not accessible.";
                }
            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception raised trying to retrieve Workday RaaS report from {workdayConfig.Value.JobReportUrl}: {ex.Message}";
            }

            return check;
        }
    }
}
