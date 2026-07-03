using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.CultureHq.HttpRest
{
    /// <summary>
    /// Client for making JSON REST requests to the CultureHQ Approved Stories API.
    /// </summary>
    /// <remarks>
    /// The request/response functionality lives in <see cref="RestClientBase"/>; this type
    /// wires in the CultureHQ configuration and Bearer token service, and sets
    /// case-insensitive JSON to match the camelCase API payload.
    /// </remarks>
    public sealed class CultureHqRestClient : RestClientBase
    {
        public CultureHqRestClient(
            HttpClient httpClient,
            ILogger<CultureHqRestClient> logger,
            IOptions<CultureHqConfig> config,
            CultureHqTokenService tokenService)
            : base(httpClient, logger, config, tokenService)
        {
            JsonSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        }
    }
}
