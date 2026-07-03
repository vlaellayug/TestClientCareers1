using System.Runtime.CompilerServices;
using Google.Api.Gax.Grpc;
using Google.Cloud.Talent.V4;
using Ph.Gts.Api.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Service for gettings jobs for the Content Grader service
    /// </summary>
    public sealed class GtsJobForGradingService : IJobsToGradeService
    {
        private readonly GtsSearchService searchService;

        public GtsJobForGradingService(GtsSearchService searchService)
        {
            this.searchService = searchService;
        }

        /// <summary>
        /// Gets the GTS jobs for the given IDs and maps them to an Azure Job for consistency
        /// </summary>
        /// <param name="ids">The job Ids</param>
        /// <returns>The matching jobs</returns>
        public async IAsyncEnumerable<AzureJob> GetJobsToGrade(IEnumerable<string> ids, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            CallSettings callSettings = CallSettings.FromCancellationToken(cancellationToken);

            var jobTasks = ids.Select(id => this.searchService.GetJobByIdentifierAsync(JobName.Parse(id), callSettings));

            // This await will be cancelled by the token
            var results = await Task.WhenAll(jobTasks);

            // This loop iterates over the in-memory results
            foreach (var job in results.WhereNotNull())
            {
                cancellationToken.ThrowIfCancellationRequested();

                yield return job.ToAzureJob();
            }
        }
    }
}
