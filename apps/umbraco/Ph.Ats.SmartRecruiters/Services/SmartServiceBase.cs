using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.SmartRecruiters.HttpRest;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SmartRecruiters.Services
{
    /// <summary>
    /// Base class for REST services to SmartRecruiters API
    /// </summary>
    public abstract class SmartServiceBase
    {
        protected readonly SmartRestClient restClient;
        protected readonly ILogger<SmartServiceBase> logger;
        protected readonly IOptions<SmartConfig> config;
        protected readonly IImportHubClientService hubClientService;

        public SmartServiceBase(SmartRestClient restClient, ILogger<SmartServiceBase> logger, IOptions<SmartConfig> config, IImportHubClientService hubClientService)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.hubClientService = hubClientService ?? throw new ArgumentNullException(nameof(hubClientService));
        }
    }
}