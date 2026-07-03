using Ph.BasePackage.Models;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Service for getting integration information from an ATS (ie. Greenhouse)
    /// </summary>
    public interface IIntegrationInfoService
    {
        /// <summary>
        /// A method to get the JSON for the integration details for this ATS.
        /// </summary>
        /// <returns>The raw JSON or an empty string if not found</returns>
        Task<string> GetIntegrationJsonAsync();

        /// <summary>
        /// A method to get the raw custom fields JSON
        /// </summary>
        /// <returns>The raw JSON or an empty string if not found</returns>
        Task<string> GetCustomFieldsJsonAsync();

        /// <summary>
        /// Returns true if the implementation supports retrieving integration JSON
        /// </summary>
        bool SupportsIntegrationJson { get; }

        /// <summary>
        /// Gets integration checks for testing the current configration and connection to the ATS.
        /// </summary>
        /// <returns>A list of checks</returns>
        public Task<List<IntegrationCheck>> GetIntegrationChecksAsync();

        /// <summary>
        /// Gets a flag indicating whether the implementation supports integration checks.
        /// </summary>
        bool SupportsIntegrationChecks { get; } 
    }
}
