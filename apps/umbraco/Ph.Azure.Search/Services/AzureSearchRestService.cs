using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Azure.Search.Services
{
    /// <summary>
    /// This is a REST implementation of Azure search because the SDK doesn't have preview features we might want to use
    /// </summary>
    /// <remarks>
    /// We use the preview features for the "moreLikeThis" function for related jobs
    /// </remarks>
    public sealed class AzureSearchRestService : RestClientBase
    {
        public AzureSearchRestService(HttpClient httpClient, ILogger<AzureSearchRestService> logger, IOptions<AzureSearchConfig> config, EmptyTokenService tokenService)
            : base(httpClient, logger, config, tokenService)
        {
        }
    }
}