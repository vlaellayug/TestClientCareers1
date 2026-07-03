using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Ats.Greenhouse.HttpRest
{
    /// <summary>
    /// Rest client for Harvest API. As this has never been properly tested, it may need tweaking! :)
    /// </summary>
    /// <remarks>
    /// See https://developers.greenhouse.io/harvest.html
    /// </remarks>
    public sealed class HarvestRestClient : RestClientBase
    {
        public HarvestRestClient(HttpClient httpClient, ILogger<HarvestRestClient> logger, IOptions<HarvestConfig> config, HarvestTokenService tokenService)
            : base(httpClient, logger, config, tokenService)
        {
        }
    }
}
