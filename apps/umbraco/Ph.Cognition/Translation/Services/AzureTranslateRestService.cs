using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Cognition.Translation.Services
{
    /// <summary>
    /// Implementation of the rest service for Microsoft Translate API
    /// </summary>
    public sealed class AzureTranslateRestService : RestClientBase
    {
        public AzureTranslateRestService(HttpClient httpClient, ILogger<AzureTranslateRestService> logger, IOptions<TranslationConfig> config, ApiKeyTokenService tokenService)
            : base(httpClient, logger, config, tokenService)
        {
        }
    }
}
