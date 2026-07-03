using Google.Cloud.Talent.V4;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.Gts.Api.Extensions;
using Ph.Gts.Api.Models;
using Ph.Gts.Api.Services;
using Ph.Modules.Services;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// The job ref redirection service implemented for GTS
    /// </summary>
    public sealed class GtsJobRefRedirectService : JobRefRedirectServiceBase
    {
        private readonly GtsSearchService gtsSearchService;

        public GtsJobRefRedirectService(IOptions<JobRedirectConfig> config, GtsSearchService gtsSearchService) : base(config)
        {
            this.gtsSearchService = gtsSearchService;
        }

        /// <summary>
        /// If you pass in a job id (reference) and optional culture it returns the job URL from the careers site
        /// </summary>
        /// <param name="id">The job id</param>
        /// <param name="culture">The optional culture</param>
        /// <param name="field">The name of the job field in the Azure index that contains the Id being searched for. Defaults to the Id field (primary key)</param>
        /// <returns>The job URL or null if not found</returns>
        public override async Task<string?> GetUrlForJobReference(string id, string? culture = null, string field = "Id", CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(id) || cancellationToken.IsCancellationRequested)
            {
                return null;
            }

            Job? job;

            if (string.IsNullOrEmpty(field) || field.InvariantEquals("Id"))
            {
                job = await gtsSearchService.GetJobByReferenceAsync(id, cancellationToken: cancellationToken);
            }
            else
            {
                GtsSearchCriteria criteria = new()
                {
                    JobViewBreadth = JobView.Full,
                    EnableBroadening = false,
                    PageSize = 1,
                    SearchMode = SearchJobsRequest.Types.SearchMode.JobSearch,
                    SearchTerm = $"\"{id}\""
                };

                var response = await gtsSearchService.SearchJobsAsync(criteria, cancellationToken: cancellationToken);

                if (!response.HasResponse || response.SearchResponse.TotalSize < 1)
                {
                    return null;
                }

                job = response.SearchResponse.MatchingJobs.FirstOrDefault()?.Job;
            }

            if (job != null)
            {
                return job.Url(culture).Url;
            }

            return null;
        }
    }
}
