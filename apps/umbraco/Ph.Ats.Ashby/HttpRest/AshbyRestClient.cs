using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Ats.Ashby.HttpRest
{
    /// <summary>
    /// REST client for Ashby ATS API.
    /// </summary>
    public sealed class AshbyRestClient : RestClientBase
    {
        public AshbyRestClient(HttpClient httpClient, ILogger<AshbyRestClient> logger, IOptions<AshbyConfig> config, AshbyTokenService tokenService)
            : base(httpClient, logger, config, tokenService)
        {
        }
    }
}
