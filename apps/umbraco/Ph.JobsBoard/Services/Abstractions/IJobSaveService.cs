using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// Represents a service to save jobs
    /// </summary>
    public interface IJobSaveService
    {
        /// <summary>
        /// Gets whether there are any saved jobs
        /// </summary>
        bool HasSavedJobs { get; }

        /// <summary>
        /// Gets the Id's of the saved jobs
        /// </summary>
        HashSet<string> GetSavedJobIds();

        /// <summary>
        /// Gets all the saved jobs as a collection, async
        /// </summary>
        Task<AzureJobResult[]> GetSavedJobsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Checks whether the job has been saved
        /// </summary>
        /// <param name="id">The ID of the job to check</param>
        bool JobIsSaved(string id);

        /// <summary>
        /// Removes all saved jobs
        /// </summary>
        void RemoveAllSavedJobs();

        /// <summary>
        /// Removes a saved job by ID
        /// </summary>
        /// <param name="id">The ID of the job to remove</param>
        int RemoveSavedJob(string id);

        /// Used to sychnronise the saved jobs in a lovely async manner to ensure only valid jobs are saved across all mediums
        Task SynchroniseSavedJobsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the saved jobs with the given list of job Ids
        /// </summary>
        /// <param name="savedJobIds">The job IDs to update</param>
        int UpdateSavedJobs(IEnumerable<string> savedJobIds);
    }
}