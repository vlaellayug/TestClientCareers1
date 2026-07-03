using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Represents a service that can add or retrieve recently viewed jobs
    /// </summary>
    public interface IRecentlyViewedJobService
    {
        /// <summary>
        /// Adds a job Id to the list of recently viewed jobs
        /// </summary>
        /// <param name="id">The ID of the job to add</param>
        Task AddJobByIdAsync(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the recently viewed jobs
        /// </summary>
        /// <returns>A list of jobs</returns>
        Task<IEnumerable<AzureJobResult>> GetJobsAsync(CancellationToken cancellationToken = default);
    }
}