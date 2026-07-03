using Microsoft.Extensions.Options;
using Ph.Ats.Workday;
using Ph.Ats.Workday.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Gts.Api;
using Ph.Gts.Api.Services;

namespace Ph.Import.Ats.WorkdayGts
{
    public class WorkdayGtsIntegrationCheckService : WorkdayIntegrationCheckServiceBase
    {
        private readonly GtsConfig gtsConfig;
        private readonly GtsTenantService gtsTenantService;

        public WorkdayGtsIntegrationCheckService(IOptions<FeaturesConfig> featureConfig, IOptions<WorkdayAtsConfig> workdayConfig, IWorkdayReportClient workdayReportClient, GtsTenantService gtsTenantService, IOptions<GtsConfig> gtsConfig)
            : base(featureConfig, workdayConfig, workdayReportClient)
        {
            this.gtsConfig = gtsConfig.Value;
            this.gtsTenantService = gtsTenantService;
        }

        protected override IEnumerable<Task<IntegrationCheck>> GetAdditionalChecks()
        {
            return [this.CheckTenantExists()];
        }

        private async Task<IntegrationCheck> CheckTenantExists()
        {
            var check = new IntegrationCheck { Name = "GTS Tenant", Description = $"Checks if the default GTS tenant ({gtsConfig.TenantId}) is configured and accessible" };

            if (string.IsNullOrEmpty(gtsConfig.TenantId))
            {
                check.Status = IntegrationStatus.Error;
                check.Message = "No TenantId configured in appSettings - please check you have configured one.";
                return check;
            }

            try
            {
                var response = await gtsTenantService.GetDefaultTenantAsync();

                if (response != null)
                {
                    check.Status = IntegrationStatus.Success;
                    check.Message = $"{response.TenantName} found - ID: {response.ExternalId}";
                }
                else
                {
                    check.Status = IntegrationStatus.Error;
                    check.Message = $"Tenant not found for {gtsConfig.TenantId} (returned null)";
                }

            }
            catch (Exception ex)
            {
                check.Status = IntegrationStatus.Error;
                check.Message = $"Exception raised trying to connect to default tenant {gtsConfig.TenantId}: {ex.Message}";
            }
            return check;
        }
    }
}
