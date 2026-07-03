using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Cache;

namespace Ph.Ats.Greenhouse.HttpRest
{
    /// <summary>
    /// Used to add an API key to Greenhouse job board services, if required
    /// </summary>
    /// <remarks>
    /// You normally only need add this when submitting application forms via the API
    /// </remarks>
    public sealed class JobBoardApiKeyService : ApiKeyTokenService
    {
        protected override string CacheKeyName => "Greenhouse.JobBoard.ApiKey";

        public JobBoardApiKeyService(IOptions<GreenhouseConfig> config, AppCaches appCaches) : base(config, appCaches)
        {
        }
    }
}
