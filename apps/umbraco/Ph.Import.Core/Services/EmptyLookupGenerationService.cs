using Ph.BasePackage.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Lookup generator that does nothing, used when no lookup generation service is configured. This allows the import process to continue without lookup data, but will generate a warning alert.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class EmptyLookupGenerationService<T> : ILookupGenerationService<T> where T : class
    {
        public void ClearLookupMemoryCache()
        {
            // no-op
        }

        public Task<List<AlertModel>> GenerateLookupsAsync(IEnumerable<T> content, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new List<AlertModel>()
            {
                new(AlertType.Warning, "No Lookup service configured")
            });
        }
    }
}
