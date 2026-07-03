using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Ats.Workday.HttpRest
{
    /// <summary>
    /// Rest client for Workday client API. Currently configured to use OAuth (but you could swap for a different ITokenService if you wish).
    /// </summary>
    public sealed class WorkdayRestClient : RestClientBase
    {
        public WorkdayRestClient(HttpClient httpClient, ILogger<WorkdayRestClient> logger, IOptions<WorkdayAtsConfig> config, ITokenService tokenService) : base(httpClient, logger, config, tokenService)
        {
        }
    }
}
