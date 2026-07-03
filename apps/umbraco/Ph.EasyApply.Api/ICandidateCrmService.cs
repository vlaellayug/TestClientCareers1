using Ph.EasyApply.Api.Models;

namespace Ph.EasyApply.Api
{
    /// <summary>
    /// A service that sends candidate data to a CRM system.
    /// </summary>
    public interface ICandidateCrmService
    {
        /// <summary>
        /// Sends candidate data to a CRM system eg. Gem
        /// </summary>
        /// <param name="candidate">The candidate form model</param>
        /// <param name="ct">Optional cancellation token</param>
        /// <returns>A response object</returns>
        Task<CrmResponse> SendCandidateToCrmAsync(CandidateModel candidate, CancellationToken ct = default);

        /// <summary>
        /// Gets whether the service is configured and should be used
        /// </summary>
        /// <returns>True when configured; otherwise false</returns>
        bool IsConfigured();
    }
}
