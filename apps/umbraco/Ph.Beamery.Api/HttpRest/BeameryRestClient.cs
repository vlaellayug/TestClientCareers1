using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Beamery.Api.HttpRest
{
    /// <summary>
    /// Client for making JSON REST requests to the Beamery API
    /// </summary>
    /// <remarks>
    /// The functionality for this is in the base client
    /// </remarks>
    public class BeameryRestClient : RestClientBase
    {
        public BeameryRestClient(HttpClient httpClient, ILogger<BeameryRestClient> logger, IOptions<BeameryConfig> config, BeameryTokenService tokenService)
            : base(httpClient, logger, config, tokenService)
        {
        }
    }
}