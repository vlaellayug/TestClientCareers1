using Ph.BasePackage.Models;
using Ph.BasePackage.Services;

namespace Ph.Import.Ats.DefaultServices
{
    /// <summary>
    /// Default implementation of the integration service that does nothing
    /// </summary>
    public class DefaultIntegrationService : IIntegrationInfoService
    {
        private static readonly List<IntegrationCheck> emptyIntegrationCheckList = [];

        /// <summary>
        /// Always returns false
        /// </summary>
        public bool SupportsIntegrationJson => false;

        /// <summary>
        /// Returns an empty string
        /// </summary>
        /// <returns>Nothing</returns>
        public Task<string> GetCustomFieldsJsonAsync() => Task.FromResult(string.Empty);
        /// <summary>
        /// Returns an empty string
        /// </summary>
        /// <returns>Nothing</returns>
        public Task<string> GetIntegrationJsonAsync() => Task.FromResult(string.Empty);

        /// <summary>
        /// Gets any integration checks for testing the current configuration and connection to the ATS.
        /// </summary>
        /// <returns></returns>
        public Task<List<IntegrationCheck>> GetIntegrationChecksAsync() => Task.FromResult(emptyIntegrationCheckList);

        /// <summary>
        /// Gets whether the implementation supports integration checks.
        /// </summary>
        public bool SupportsIntegrationChecks => false;
    }
}
