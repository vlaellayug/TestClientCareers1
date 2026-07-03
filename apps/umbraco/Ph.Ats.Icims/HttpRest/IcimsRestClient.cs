using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Ats.Icims.HttpRest
{
    /// <summary>
    /// REST client for the iCIMS API. Authenticated via OAuth client credentials.
    /// </summary>
    public sealed class IcimsRestClient : RestClientBase
    {
        public IcimsRestClient(HttpClient httpClient, ILogger<IcimsRestClient> logger, IOptions<IcimsConfig> config, IcimsOAuthTokenService tokenService)
            : base(httpClient, logger, config, tokenService)
        {
        }
    }
}
