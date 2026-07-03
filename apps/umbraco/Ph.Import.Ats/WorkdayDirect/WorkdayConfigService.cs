using System.Text.Json;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.BasePackage.Services;

namespace Ph.Import.Ats.WorkdayDirect
{
    /// <summary>
    /// Gets the configuration for Workday for use in the ATS dashboard
    /// </summary>
    public class WorkdayConfigService : IAtsConfigService
    {
        private readonly IOptions<WorkdayConfig> config;

        public WorkdayConfigService(IOptions<WorkdayConfig> config)
        {
            this.config = config;
        }


        public string EndpointUrl => this.config.Value.Endpoints.OAuthTokenEndpoint.AbsoluteUri;

        public string Username => string.Join(", ", this.config.Value.GetLanguages());

        public string GetConfigJson() => JsonSerializer.Serialize(config.Value);
    }
}