using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.Lever.HttpRest;
using Ph.Ats.Lever.Models;
using Ph.Rest;

namespace Ph.Ats.Lever.Services
{
    /// <summary>
    /// Service that retrieves jobs from the Greenhouse Job Board API
    /// </summary>
    public sealed class LeverPostingService
    {
        private readonly LeverRestClient restClient;
        private readonly IOptions<LeverConfig> config;

        /// <summary>
        /// Instantiates the service with the rest client responsible for fetching the data
        /// </summary>
        /// <param name="restClient">The job board rest client</param>
        public LeverPostingService(LeverRestClient restClient, IOptions<LeverConfig> config)
        {
            this.restClient = restClient ?? throw new ArgumentNullException(nameof(restClient));
            this.config = config;
        }

        /// <summary>
        /// Gets a collection of jobs
        /// </summary>
        /// <returns>A wrapper that contains a job list</returns>
        /// <remarks>
        /// See https://github.com/lever/postings-api/blob/master/README.md#api-methods
        /// </remarks>
        public async Task<ResponseWrapper<IEnumerable<LeverJob>>> GetAllJobs(bool includeJson = false, CancellationToken cancellationToken = default)
        {
            var qs = new Dictionary<string, StringValues>()
            {
                { "mode", "json" },
                { "limit", config.Value.JobsLimit.ToString() }
            };

            return await restClient.Get<IEnumerable<LeverJob>>(config.Value.CompanyId, qs, includeJson, cancellationToken);
        }

        /// <summary>
        /// Gets a single job by Id
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <param name="includeJson">Whether to include raw JSON in response</param>
        public async Task<ResponseWrapper<LeverJob>> GetJobById(string id, bool includeJson = false, CancellationToken cancellationToken = default)
        {
            return await restClient.Get<LeverJob>(config.Value.CompanyId, includeJson, cancellationToken: cancellationToken, [id]);
        }
    }
}
