using Ph.EasyApply.Abstractions.Models;

namespace Ph.EasyApply.GenericApi.Services
{
    /// <summary>
    /// Disk based cache service for Easy Apply application forms
    /// </summary>
    public interface IApplicationFormDiskCacheService
    {
        /// <summary>
        /// Gets the form, if found
        /// </summary>
        /// <param name="jobId">The job identifier</param>
        /// <param name="languageCode">The culture code</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>A form response or null if no cached form found</returns>
        Task<ApplicationFormResponse?> GetAsync(string jobId, string? languageCode, CancellationToken ct);

        /// <summary>
        /// Caches a form using the job ID and language code as the cache key
        /// </summary>
        /// <param name="jobId">The job identifier</param>
        /// <param name="languageCode">The culture code</param>
        /// <param name="form">The form to cache</param>
        /// <param name="ct">Cancellation token</param>
        Task SetAsync(string jobId, string? languageCode, ApplicationFormResponse form, CancellationToken ct);
    }
}
