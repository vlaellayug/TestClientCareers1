using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.HttpRest
{
    /// <summary>
    /// REST client for SuccessFactors API
    /// </summary>
    /// <remarks>    
    /// </remarks>
    public sealed class SuccessFactorsRestClient : RestClientBase
    {
        public SuccessFactorsRestClient(HttpClient httpClient, ILogger<SuccessFactorsRestClient> logger, IOptions<SuccessFactorsConfig> config, ITokenService tokenService)
            : base(httpClient, logger, config, tokenService)
        {
        }
    }
}