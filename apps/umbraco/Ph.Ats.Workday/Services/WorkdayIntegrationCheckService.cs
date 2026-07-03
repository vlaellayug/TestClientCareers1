using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;

namespace Ph.Ats.Workday.Services
{
    public sealed class WorkdayIntegrationCheckService : WorkdayIntegrationCheckServiceBase
    {
        public WorkdayIntegrationCheckService(IOptions<FeaturesConfig> featureConfig, IOptions<WorkdayAtsConfig> workdayConfig, IWorkdayReportClient workdayReportClient)
            : base(featureConfig, workdayConfig, workdayReportClient)
        {
        }
    }
}
