using Microsoft.AspNetCore.Http;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Content;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// A service that returns jobs from a cache
    /// </summary>
    public interface ICachedJobService
    {
        /// <summary>
        /// Gets a single job mapping the current "empty" job model to the job in index with the passed identifier
        /// Uses a cache to avoid repeated calls to search service
        /// </summary>
        /// <param name="currentJob">The current empty job model</param>
        /// <param name="id">The job ID</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="culture">The current culture</param>
        /// <param name="relatedJobs">Whether to include related jobs (or not)</param>
        /// <returns>A job, or null if not in cache or the ID doesn't exist</returns>
        Task<JobDetail?> GetJobById(JobDetail currentJob, string id, HttpRequest request, string culture, bool relatedJobs = true, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a single job by its ID and uses a cache to avoid repeated calls to search service
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>A job, or null if not found</returns>
        Task<AzureJob?> GetJobById(string id, CancellationToken ct = default);
    }
}