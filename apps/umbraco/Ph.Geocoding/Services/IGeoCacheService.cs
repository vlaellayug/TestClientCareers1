using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Ph.Geocoding.Models;

namespace Ph.Geocoding.Services
{
    /// <summary>
    /// Represents a service that can cache geocoding requests
    /// </summary>
    public interface IGeoCacheService
    {
        void AddToCache(string key, LocationAddress address);

        bool TryGetFromCache(string key, [NotNullWhen(returnValue: true)] out LocationAddress? address);

        Task<ConcurrentDictionary<string, LocationAddress>> LoadCacheAsync(CancellationToken cancellationToken = default);

        Task SaveCacheAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the absolute path to the on-disk cache directory (for display/diagnostics).
        /// </summary>
        string CacheDirectory { get; }

        /// <summary>
        /// Deletes the on-disk cache (and clears the in-memory copy) so it is rebuilt on the next geocode.
        /// </summary>
        /// <returns>True if the cache was deleted (or did not exist); false if deletion failed.</returns>
        Task<bool> DeleteCacheAsync(CancellationToken cancellationToken = default);
    }
}
