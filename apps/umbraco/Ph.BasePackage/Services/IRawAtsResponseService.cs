using Microsoft.AspNetCore.Mvc;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Used for a class that can return a "raw" response from an ATS, such as the XML or JSON
    /// </summary>
    public interface IRawAtsResponseService
    {
        /// <summary>
        /// Gets the raw content response from the ATS
        /// </summary>
        /// <returns>An action result</returns>
        Task<IActionResult> GetRawAtsResponse(CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets whether this service response returning a raw response
        /// </summary>
        public bool SupportsRawResponse { get; }
    }
}
