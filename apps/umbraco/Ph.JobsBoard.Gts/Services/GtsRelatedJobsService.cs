using System.Text;
using Google.Cloud.Talent.V4;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Gts.Api.Models;
using Ph.Gts.Api.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules;
using Umbraco.Cms.Core.Cache;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Service for getting jobs related to another job or jobs
    /// </summary>
    public sealed class GtsRelatedJobsService : IRelatedJobsService
    {
        private readonly GtsSearchService gtsSearchService;
        private readonly AppCaches appCaches;
        private readonly IOptions<PersonalisationConfig> personalisationConfig;

        public GtsRelatedJobsService(GtsSearchService gtsSearchService, AppCaches appCaches, IOptions<PersonalisationConfig> personalisationConfig)
        {
            this.gtsSearchService = gtsSearchService ?? throw new ArgumentNullException(nameof(gtsSearchService));
            this.appCaches = appCaches;
            this.personalisationConfig = personalisationConfig;
        }

        /// <summary>
        /// Gets any jobs that are similar to this one
        /// </summary>
        /// <param name="id">The job ID to compare</param>
        /// <param name="maxJobs">The maximum similar jobs to return</param>
        /// <param name="culture">Optional culture</param>
        /// <returns>A collection of similar jobs</returns>
        public async Task<IEnumerable<AzureJobResult>> GetRelatedJobsAsync(string id, int maxJobs = 3, string? culture = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(id))
            {
                return [];
            }

            var jobs = (await gtsSearchService.GetRelatedJobsAsync(id, maxJobs, cancellationToken: cancellationToken)).ToAzureJobResults();

            return jobs;
        }

        public async Task<IEnumerable<AzureJobResult>> GetRelatedJobsAsync<T>(T? job, int maxJobs = 3, string? culture = null, CancellationToken ct = default) where T: class
        {
            if (job is Job jobBase)
            {
                var jobs = (await gtsSearchService.GetRelatedJobsAsync(jobBase, maxJobs, cancellationToken: ct)).ToAzureJobResults();
                return jobs;
            }

            return [];
        }

        /// <summary>
        /// Hacky method for GTS
        /// </summary>
        public async Task<IEnumerable<AzureJobResult>> GetRelatedJobsAsync(PersonalisationData personalisationData, int maxJobs = 3, string? culture = null, CancellationToken ct = default)
        {
            if (personalisationData == null)
            {
                return [];
            }

            if (personalisationData.HasViewedJobs && personalisationData.ViewJobIds.Count > 3)
            {
                if (maxJobs > 20)
                {
                    maxJobs = 20;
                }

                var ids = personalisationData.GetTopViewJobIds(personalisationConfig.Value.MaxJobsToConsider);

                string cacheKey = "TopViewed:" + string.Join("|", ids.OrderBy(x => x));

                var jobs = await appCaches.RuntimeCache.GetUmbracoCacheItemAsync(cacheKey, () => GetRecommendations(personalisationData, ids, maxJobs, ct), 1);

                return jobs ?? [];
            }

            return [];
        }

        private async Task<IEnumerable<AzureJobResult>?> GetRecommendations(PersonalisationData personalisationData, IEnumerable<string> ids, int maxJobs, CancellationToken ct = default)
        {
            // Get the most frequently viewed job titles and categories

            var jobs = await gtsSearchService.GetMultipleJobsByReferenceAsync(ids, ct: ct);

            if (jobs == null)
            {
                return null;
            }

            var titles = new StringBuilder();
            var cats = new List<JobCategory>();

            // Adds the titles, weighted by view frequency

            foreach (var job in jobs)
            {
                if (personalisationData.ViewJobIds.TryGetValue(job.RequisitionId, out int weighting))
                {
                    for (int i = 0; i < weighting; i++)
                    {
                        titles.AppendLine(job.Title).Append(' ');
                        cats.AddRange(job.DerivedInfo.JobCategories);
                    }
                }
                else
                {
                    titles.AppendLine(job.Title);
                }
            }

            var mostFrequentWords = StringHelper.MostFrequentWords(titles.ToString(), personalisationConfig.Value.MaxTermsToConsider);

            // Build a new search using most frequently occuring words in candidate's viewed jobs list

            string newSearchTerm = string.Join(" ", mostFrequentWords);

            var criteria = new GtsSearchCriteria()
            {
                PageSize = maxJobs,
                JobCategories = cats,
                SearchTerm = newSearchTerm,
                JobViewBreadth = JobView.Full
            };

            var searchResponse = await gtsSearchService.SearchJobsAsync(criteria, cancellationToken: ct);

            if (searchResponse.HasResponse)
            {
                return searchResponse.SearchResponse.MatchingJobs.ToAzureJobResults();
            }

            return [];
        }
    }
}
