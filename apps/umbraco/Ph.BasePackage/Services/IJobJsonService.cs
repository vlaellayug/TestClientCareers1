using Ph.BasePackage.Models;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Used by ATS services that implement getting job detail JSON
    /// </summary>
    public interface IJobJsonService
    {
        /// <summary>
        /// A method to get the JSON for a single job detail. See <see cref="SupportsJobJson"/> as to whether this can be called.
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <returns>The raw JSON or an emtpy string if not found</returns>
        Task<string> GetJobJsonAsync(string id, CancellationToken cancellation = default);

        /// <summary>
        /// Returns true if the implementation supports retrieving the job JSON via <see cref="GetJobJsonAsync(string)"/> call
        /// </summary>
        bool SupportsJobJson { get; }

        /// <summary>
        /// Returns true if the service supports an ATS job search
        /// </summary>
        bool SupportsJobSearch { get; }

        /// <summary>
        /// Method to search ATS jobs
        /// </summary>
        /// <param name="id">The job ID</param>
        /// <param name="reference">The job reference (remote ATS code)</param>
        /// <param name="keyword">For keyword searches</param>
        /// <returns>A response containing the jobs</returns>
        Task<DataResponse<AtsJob>> SearchJobsAsync(string? id = null, string? reference = null, string? keyword = null, CancellationToken cancellation = default);
    }
}
