using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Ats.Lever.HttpRest
{
    /// <summary>
    /// REST client for Lever JobBoard
    /// </summary>
    public sealed class LeverRestClient : RestClientBase
    {
        public LeverRestClient(HttpClient httpClient, ILogger<LeverRestClient> logger, IOptions<LeverConfig> config, EmptyTokenService tokenService)
           : base(httpClient, logger, config, tokenService)
        {
        }
    }
}
