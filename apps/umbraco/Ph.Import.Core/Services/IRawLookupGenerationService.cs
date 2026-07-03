using Ph.BasePackage.Core;
using Ph.BasePackage.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Used to generate lookups from the "raw" ATS Data
    /// </summary>
    /// <typeparam name="N">The ATS job model</typeparam>
    public interface IRawLookupGenerationService<in N> where N : INewContent
    {
        Task<List<AlertModel>> GenerateLookupsAsync(IEnumerable<N> newContent, CancellationToken cancellationToken = default);
    }
}