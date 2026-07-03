using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Ats.SmartRecruiters.HttpRest
{
    /// <summary>
    /// REST client for SmartRecruiters API
    /// </summary>
    /// <remarks>
    /// See https://developers.smartrecruiters.com/docs
    /// </remarks>
    public sealed class SmartRestClient : RestClientBase
    {
        public SmartRestClient(HttpClient httpClient, ILogger<SmartRestClient> logger, IOptions<SmartConfig> config, ITokenService tokenService) : base(httpClient, logger, config, tokenService)
        {
        }
    }
}
