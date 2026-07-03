using Microsoft.Extensions.Options;
using Ph.Import.Core.Services;

namespace Ph.Gts.Api.Services
{
    public sealed class GtsServiceInfo : IServiceInfo
    {
        private readonly IOptions<GtsConfig> gtsConfig;

        public GtsServiceInfo(IOptions<GtsConfig> gtsConfig)
        {
            this.gtsConfig = gtsConfig;
        }

        /// <summary>
        /// Gets information about the GTS service
        /// </summary>
        /// <returns>A dictionary</returns>
        public Dictionary<string, string> GetServiceInfo()
        {
            return new Dictionary<string, string>
            {
                { "Search Service", "Google Talent Solutions" },
                { "GTS Project", this.gtsConfig.Value.ProjectName.ToString() },
                { "GTS Tenant", this.gtsConfig.Value.TenantName.ToString() },
                { "GTS Version", typeof(Google.Cloud.Talent.V4.JobServiceClient).Assembly.GetName().Version?.ToString() ?? "v4"}
            };
        }
    }
}
