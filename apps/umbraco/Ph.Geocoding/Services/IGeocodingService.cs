using Ph.BasePackage.Models;
using Ph.Geocoding.Models;

namespace Ph.Geocoding.Services
{
    public interface IGeocodingService
    {
        /// <summary>
        /// Gets whether geocoding is both enabled and configured. Callers can short-circuit on this
        /// before building address strings.
        /// </summary>
        bool IsAvailable { get; }

        /// <summary>
        /// Gets whether the circuit breaker has tripped (too many consecutive failures), in which case no
        /// further geocoding will be attempted for the remainder of this service's lifetime.
        /// </summary>
        bool IsCircuitOpen { get; }

        /// <summary>
        /// Geocodes the address only when geocoding is available (enabled and configured). When it is
        /// not available this returns an empty response without making an API call. The cache is loaded
        /// lazily on first use, so callers do not need to manage the cache lifecycle themselves.
        /// </summary>
        /// <param name="address">The address string to geocode</param>
        /// <param name="cancellationToken">A cancellation token</param>
        /// <returns>A response (with no model when geocoding is unavailable or no result was found)</returns>
        Task<DatumResponse<LocationAddress>> GeocodeIfAvailableAsync(string address, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the latitude/longitude coordinate from an address string. This always calls the API
        /// (subject to the cache) regardless of the <see cref="IsAvailable"/> gate.
        /// </summary>
        Task<DatumResponse<LocationAddress>> GetLocationFromAddressAsync(string address, CancellationToken cancellationToken = default);

        /// <summary>
        /// Loads the geocoding cache. Safe to call repeatedly; only the first call hits disk.
        /// </summary>
        Task LoadCacheAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Persists any new cache entries accumulated during this run.
        /// </summary>
        Task SaveCacheAsync(CancellationToken cancellationToken = default);
    }
}
