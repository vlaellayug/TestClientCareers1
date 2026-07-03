using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.EasyApply.Api.Gem;
using Ph.Rest;

namespace Ph.EasyApply.Api.Gem.HttpRest
{
    /// <summary>
    /// REST client for making JSON requests to GEM's API
    /// </summary>
    public sealed class GemRestClient : RestClientBase
    {
        private static readonly JsonSerializerOptions GemSerialisationOptions = new()
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull // Ignore null values
        };

        public GemRestClient(HttpClient httpClient, ILogger<RestClientBase> logger, IOptions<GemConfig> configOptions, GemApiKeyTokenService tokenService)
            : base(httpClient, logger, configOptions, tokenService)
        {
            JsonSerializerOptions = GemSerialisationOptions;
        }
    }
}
