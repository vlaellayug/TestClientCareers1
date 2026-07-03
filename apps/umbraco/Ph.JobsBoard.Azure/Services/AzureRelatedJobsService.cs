using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Microsoft.Extensions.Options;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules;
using System.Text;
using Umbraco.Cms.Core.Cache;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Service for getting jobs related to another job or jobs
    /// </summary>
    public sealed class AzureRelatedJobsService : IRelatedJobsService
    {
        private readonly IAzureSearchService azureSearchService;
        private readonly AppCaches appCaches;
        private readonly IOptions<PersonalisationConfig> personalisationConfig;

        // Built once at type initialisation (thread-safe by the CLR) and never mutated afterwards.
        // The previous lazy "if (null) { assign; then populate }" pattern published a partially-built
        // instance and let concurrent callers mutate the same SelectedFields list — a cold-start race.
        private static readonly GetDocumentOptions RelatedDocumentOptions = CreateRelatedDocumentOptions();

        public AzureRelatedJobsService(IAzureSearchService azureSearchService, AppCaches appCaches, IOptions<PersonalisationConfig> personalisationConfigOptions)
        {
            this.azureSearchService = azureSearchService ?? throw new ArgumentNullException(nameof(azureSearchService));
            this.appCaches = appCaches ?? throw new ArgumentNullException(nameof(appCaches));
            personalisationConfig = personalisationConfigOptions ?? throw new ArgumentNullException(nameof(personalisationConfigOptions));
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

            var jobs = await azureSearchService.GetSimilarVacanciesAsync(id, maxJobs, culture, cancellationToken: cancellationToken);

            return jobs;
        }

        public async Task<IEnumerable<AzureJobResult>> GetRelatedJobsAsync<T>(T job, int maxJobs = 3, string? culture = null, CancellationToken cancellationToken = default) where T : class
        {
            if (job is AzureJobBase jobBase) 
            {
                return await GetRelatedJobsAsync(jobBase.Id, maxJobs, culture, cancellationToken);
            }

            return [];
        }

        /// <summary>
        /// Gets any jobs that are most similar to the ones in the current personalisation data
        /// </summary>
        /// <param name="personalisationData">The personalisation data</param>
        /// <param name="maxJobs">The maximum similar jobs to return</param>
        /// <param name="culture">Optional culture</param>
        /// <returns>A collection of relevant jobs</returns>
        /// <remarks>
        /// It takes the top viewed jobs and then extracts the most frequent words in the job titles (weighted by views) and then uses that to perform a new search
        /// Not sure how good this is, but it's relatively efficient even for large amounts of vacancies
        /// Added some short-term caching for repeat page loads.
        /// </remarks>
        public async Task<IEnumerable<AzureJobResult>> GetRelatedJobsAsync(PersonalisationData personalisationData, int maxJobs = 3, string? culture = null, CancellationToken cancellationToken = default)
        {
            if (personalisationData == null)
            {
                return [];
            }

            if (personalisationData.HasViewedJobs)
            {
                if (maxJobs > 20)
                {
                    maxJobs = 20;
                }

                var ids = personalisationData.GetTopViewJobIds(personalisationConfig.Value.MaxJobsToConsider);

                string cacheKey = "TopViewed:" + string.Join("|", ids.OrderBy(x => x));

                var response = await appCaches.RuntimeCache.GetUmbracoCacheItemAsync(cacheKey, () => GetRecommendations(personalisationData, ids, maxJobs, cancellationToken: cancellationToken), 1);

                if (response != null)
                {
                    var jobMatches = await response.GetResultsAsync().Select(x => x.Document).ToArrayAsync(cancellationToken: cancellationToken);

                    return jobMatches;
                }
            }

            return [];
        }

        private async Task<SearchResults<AzureJobResult>?> GetRecommendations(PersonalisationData personalisationData, IEnumerable<string> ids, int maxJobs, CancellationToken cancellationToken = default)
        {
            // Get the most frequently viewed job titles

            var jobs = azureSearchService.GetMultipleVacanciesByIdAsync<AzureJobResult>(ids, RelatedDocumentOptions, cancellationToken: cancellationToken);

            if (jobs == null)
            {
                return null;
            }

            var titles = new StringBuilder();

            // Adds the titles, weighted by view frequency

            await foreach (var job in jobs)
            {
                if (personalisationData.ViewJobIds.TryGetValue(job.Id, out int weighting))
                {
                    for (int i = 0; i < weighting; i++)
                    {
                        titles.AppendLine(job.Title);
                    }
                }
                else
                {
                    titles.AppendLine(job.Title);
                }
            }

            // Return null if no jobs were found
            if (titles.Length == 0)
            {
                return null;
            }

            var mostFrequentWords = StringHelper.MostFrequentWords(titles.ToString(), personalisationConfig.Value.MaxTermsToConsider);

            // Build a new search using most frequently occuring words in candidate's viewed jobs list

            string newSearchTerm = string.Join(" ", mostFrequentWords);

            var options = new SearchOptions
            {
                QueryType = SearchQueryType.Simple,
                IncludeTotalCount = false,
                ScoringProfile = SearchConstants.DefaultScoringProfileName,
                Size = maxJobs
            };

            foreach (var field in AzureJobResult.FieldNames)
            {
                options.Select.Add(field);
            }

            options.SearchFields.Add(nameof(AzureJob.Title));
            options.SearchFields.Add(nameof(AzureJob.Description));

            // Remove jobs already viewed

            options.Filter = string.Format("not search.in({0}, '{1}', ',')", nameof(AzureJobBase.Id), string.Join(",", ids));

            var response = await azureSearchService.SearchAsync<AzureJobResult>(newSearchTerm, options, cancellationToken: cancellationToken);

            return response;
        }

        private static GetDocumentOptions CreateRelatedDocumentOptions()
        {
            var options = new GetDocumentOptions();
            options.SelectedFields.Add(nameof(AzureJobResult.Id));
            options.SelectedFields.Add(nameof(AzureJobResult.Title));
            return options;
        }
    }
}
