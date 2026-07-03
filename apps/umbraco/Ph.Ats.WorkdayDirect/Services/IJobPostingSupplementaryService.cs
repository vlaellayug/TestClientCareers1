using Ph.Ats.WorkdayDirect.Rest.Models.Report.JobPostingSupplementary;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Defines the contract for services that retrieve job posting supplementary data.
    /// This data is typically used to enrich job postings with additional information
    /// that might not be directly available in the primary job requisition data.
    /// </summary>
    public interface IJobPostingSupplementaryService
    {
        /// <summary>
        /// Retrieves a comprehensive report of job posting supplementary data.
        /// This method is suitable for fetching all available supplementary information
        /// for job postings, potentially for bulk processing or display.
        /// </summary>
        /// <param name="languageCode">
        /// An optional ISO 639-1 language code (e.g., "en", "fr") to filter the supplementary data
        /// by the desired language. If not provided, a default language may be used or all languages returned.
        /// </param>
        /// <param name="useCache">
        /// A boolean flag indicating whether to utilize cached data if available.
        /// Setting this to true can improve performance by avoiding redundant data retrieval.
        /// </param>
        /// <param name="cancellationToken">
        /// A <see cref="CancellationToken"/> to observe for cancellation requests.
        /// </param>
        /// <returns>
        /// A <see cref="Task{JobPostingSupplementaryReport}"/> representing the asynchronous operation.
        /// The task result contains the <see cref="JobPostingSupplementaryReport"/> object,
        /// which encapsulates all retrieved supplementary job posting data.
        /// </returns>
        Task<JobPostingSupplementaryReport> GetReportAsync(
            string? languageCode = null,
            bool useCache = true,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves specific job posting supplementary data by its unique job requisition identifier.
        /// This method is useful for fetching supplementary details for a single, identified job posting.
        /// </summary>
        /// <param name="jobReqId">
        /// The unique identifier of the job requisition for which to retrieve supplementary data.
        /// </param>
        /// <param name="languageCode">
        /// An optional ISO 639-1 language code (e.g., "en", "fr") to filter the supplementary data
        /// by the desired language. If not provided, a default language may be used.
        /// </param>
        /// <param name="useCache">
        /// A boolean flag indicating whether to utilize cached data if available.
        /// Setting this to true can improve performance by avoiding redundant data retrieval.
        /// </param>
        /// <param name="cancellationToken">
        /// A <see cref="CancellationToken"/> to observe for cancellation requests.
        /// </param>
        /// <returns>
        /// A <see cref="Task{JobPostingSupplementaryEntry?}"/> representing the asynchronous operation.
        /// The task result contains a nullable <see cref="JobPostingSupplementaryEntry"/> object.
        /// It will be the supplementary entry if found, or null if no supplementary data
        /// exists for the given job requisition ID and language.
        /// </returns>
        Task<JobPostingSupplementaryEntry?> GetByJobReqIdAsync(
            string jobReqId,
            string? languageCode = null,
            bool useCache = true,
            CancellationToken cancellationToken = default);
    }
}