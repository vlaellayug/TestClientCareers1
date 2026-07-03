using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.Greenhouse.HttpRest;
using Ph.Ats.Greenhouse.Models;
using Ph.BasePackage.Services;
using Ph.Rest;
using System.Text.Json;

namespace Ph.Ats.Greenhouse.Services
{
    /// <summary>
    /// Service that retrieves job dates from the Greenhouse Harvest API
    /// </summary>
    public sealed class HarvestService : IAtsConfigService
    {
        private readonly HarvestRestClient restClient;
        private readonly IOptions<HarvestConfig> config;

        /// <summary>
        /// Instantiates the service with the rest client responsible for getting jobs from Harvest
        /// </summary>
        /// <param name="restClient">The rest client</param>
        public HarvestService(HarvestRestClient restClient, IOptions<HarvestConfig> config)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.config = config;
        }

        public string EndpointUrl => config.Value.ApiBaseUri.ToString();

        public string Username => config.Value.ApiKey ?? string.Empty;

        /// <summary>
        /// Gets a collection of job publish dates
        /// </summary>
        /// <returns>A wrapper that contains a list of job publish dates</returns>
        /// <remarks>See https://developers.greenhouse.io/job-board.html#list-jobs </remarks>
        /// <remarks>Note: This call returns paged items, however, it should not be returning over 500 items per page </remarks>
        public async Task<ResponseWrapper<IEnumerable<JobDate>>> GetAllJobDates(CancellationToken cancellationToken = default)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "live", "true" },
                { "per_page", 500.ToString() },
                { "active", "true" },
                { "page", 1.ToString() }
            };

            return await restClient.Get<IEnumerable<JobDate>>("job_posts", qs, cancellationToken: cancellationToken);
        }

        public string GetConfigJson()
        {
            return JsonSerializer.Serialize(config.Value);
        }
    }
}
