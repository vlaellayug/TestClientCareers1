using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Services.Abstractions
{
    /// <summary>
    /// A service to retrieve jobs for the content grader service
    /// </summary>
    public interface IJobsToGradeService
    {
        /// <summary>
        /// Gets the jobs to grade based on their IDs
        /// </summary>
        /// <param name="ids">The job IDs</param>
        /// <returns>A list of jobs</returns>
        public IAsyncEnumerable<AzureJob> GetJobsToGrade(IEnumerable<string> ids, CancellationToken cancellationToken = default);
    }
}
