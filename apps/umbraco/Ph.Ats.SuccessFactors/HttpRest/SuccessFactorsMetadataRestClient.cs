using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.HttpRest
{
    /// <summary>
    /// REST client for large SuccessFactors metadata requests.
    /// </summary>
    public sealed class SuccessFactorsMetadataRestClient : RestClientBase
    {
        public SuccessFactorsMetadataRestClient(HttpClient httpClient, ILogger<SuccessFactorsMetadataRestClient> logger, IOptions<SuccessFactorsConfig> config, ITokenService tokenService)
            : base(httpClient, logger, config, tokenService)
        {
        }
    }
}
