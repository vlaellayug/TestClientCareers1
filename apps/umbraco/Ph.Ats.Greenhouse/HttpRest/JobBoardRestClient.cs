using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Rest;

namespace Ph.Ats.Greenhouse.HttpRest
{
    /// <summary>
    /// REST client for Greenhouse JobBoard
    /// </summary>
    /// <remarks>
    /// See https://developers.greenhouse.io/job-board.html
    /// </remarks>
    public sealed class JobBoardRestClient : RestClientBase
    {
        public JobBoardRestClient(HttpClient httpClient, ILogger<JobBoardRestClient> logger, IOptions<GreenhouseConfig> config, JobBoardApiKeyService tokenService)
            : base(httpClient, logger, config, tokenService)
        {
        }
    }
}
