using Ph.BasePackage.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Service for generating lookups (filters)
    /// </summary>
    public interface ILookupGenerationService<T> where T : class
    {
        /// <summary>
        /// Generates the lookups (filters) from the passed in content list
        /// </summary>
        /// <param name="content">The content</param>
        /// <returns>A list of alerts</returns>
        Task<List<AlertModel>> GenerateLookupsAsync(IEnumerable<T> content, CancellationToken cancellationToken = default);

        /// <summary>
        /// Used to clear the lookups cached in memory (not disk)
        /// </summary>
        void ClearLookupMemoryCache();
    }
}
