using Ph.Ats.SuccessFactors.Models;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Provides the subset of SuccessFactors metadata operations used by the generic application adapter.
    /// </summary>
    public interface ISuccessFactorsMetadataService
    {
        /// <summary>
        /// Gets the merged apply-field metadata for a specific template.
        /// </summary>
        Task<List<CombinedApplyField>> GetMergedApplyFields(string templateEntityName, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the conservative core field set shared across templates.
        /// </summary>
        Task<List<CoreApplyField>> GetCoreApplyFields(CancellationToken cancellationToken = default);
    }
}
