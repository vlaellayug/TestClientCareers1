using Ph.BasePackage.Models;
using Ph.BasePackage.Services;

namespace Ph.Import.Ats.DefaultServices
{
    /// <summary>
    /// The default implementation that assumes the ATS doesn't support retrieval of a single job (eg. Workday doesn't)
    /// This can be overriden by other implementations that do. It is specifcally designed to not do anything, so it is safe to use.
    /// </summary>
    public sealed class DefaultJobJsonService : IJobJsonService
    {
        /// <summary>
        /// No, we don't
        /// </summary>
        public bool SupportsJobJson => false;

        /// <summary>
        /// No
        /// </summary>
        public bool SupportsJobSearch => false;

        /// <summary>
        /// Not implemented
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        public Task<string> GetJobJsonAsync(string id, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        /// <summary>
        /// Not implemented
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        Task<DataResponse<AtsJob>> IJobJsonService.SearchJobsAsync(string? id, string? reference, string? keyword, CancellationToken ct) => throw new NotImplementedException();
    }
}
