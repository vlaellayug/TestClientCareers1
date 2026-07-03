using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Geocoding.HttpRest
{
    /// <summary>
    /// REST client for the Google Geocoding API
    /// </summary>
    public sealed class GoogleRestClient : RestClientBase
    {
        public GoogleRestClient(HttpClient httpClient, ILogger<GoogleRestClient> logger, IOptions<GoogleApiConfig> config, EmptyTokenService tokenService) : base(httpClient, logger, config, tokenService)
        {
        }
    }
}
