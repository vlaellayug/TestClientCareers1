using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Models;
using Ph.Geocoding.Helpers;
using Ph.Geocoding.Models;

namespace Ph.Geocoding.Services
{
    /// <summary>
    /// Service for geocoding addresses using the Google Maps geocoding service
    /// </summary>
    /// <remarks>
    /// See https://developers.google.com/maps/documentation/geocoding
    /// </remarks>
    public sealed class GoogleGeocodingService : IGeocodingService
    {
        private readonly GeocodingRestService restService;
        private readonly IGeoCacheService geoCacheService;
        private readonly IOptions<GoogleApiConfig> config;
        private readonly ILogger<GoogleGeocodingService> logger;

        // Ensures the cache is only loaded from disk once per service lifetime, regardless of how many
        // callers (or how many concurrent locations) trigger geocoding.
        private readonly SemaphoreSlim cacheLoadLock = new(1, 1);
        private bool cacheLoaded;

        // So the "enabled but unconfigured" warning is logged once, not per address.
        private int unconfiguredWarningLogged;

        // Circuit breaker: count consecutive live-API failures; once the threshold trips we stop attempting
        // for the rest of this service's lifetime (one import run, since the service is scoped).
        private int consecutiveFailures;
        private bool circuitOpen;

        public GoogleGeocodingService(GeocodingRestService restService, IGeoCacheService geoCacheService, IOptions<GoogleApiConfig> config, ILogger<GoogleGeocodingService> logger)
        {
            this.restService = restService ?? throw new ArgumentNullException(nameof(restService));
            this.geoCacheService = geoCacheService ?? throw new ArgumentNullException(nameof(geoCacheService));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.logger = logger;
        }

        /// <inheritdoc />
        public bool IsAvailable => config.Value.IsAvailable;

        /// <inheritdoc />
        public bool IsCircuitOpen => circuitOpen;

        /// <inheritdoc />
        public async Task<DatumResponse<LocationAddress>> GeocodeIfAvailableAsync(string address, CancellationToken cancellationToken = default)
        {
            if (!config.Value.IsAvailable)
            {
                // Warn once if geocoding was switched on but no key was supplied - otherwise stay silent,
                // since most integrations legitimately never enable it.
                if (config.Value.IsEnabledButUnconfigured && Interlocked.Exchange(ref unconfiguredWarningLogged, 1) == 0)
                {
                    logger.LogWarning("Geocoding is enabled but no {key} is configured - addresses will not be geocoded", nameof(GoogleApiConfig.GeocodingApiKey));
                }

                return new DatumResponse<LocationAddress>();
            }

            // Circuit is open after too many consecutive failures - stop making doomed requests.
            if (circuitOpen)
            {
                return new DatumResponse<LocationAddress>();
            }

            await EnsureCacheLoadedAsync(cancellationToken);

            var response = await GetLocationFromAddressAsync(address, cancellationToken);

            UpdateCircuitState(response);

            return response;
        }

        /// <summary>
        /// Tracks consecutive failures and trips the circuit breaker once the configured threshold is reached.
        /// A cache hit or any successful geocode resets the counter.
        /// </summary>
        private void UpdateCircuitState(DatumResponse<LocationAddress> response)
        {
            // A cache hit never touched the API, so it should neither count as a failure nor reset the breaker.
            if (response.CacheHit)
            {
                return;
            }

            if (response.HasData)
            {
                consecutiveFailures = 0;
                return;
            }

            var threshold = config.Value.ConsecutiveFailureThreshold;

            if (threshold <= 0)
            {
                return; // breaker disabled
            }

            consecutiveFailures++;

            if (consecutiveFailures >= threshold)
            {
                circuitOpen = true;
                logger.LogWarning("Geocoding circuit breaker tripped after {count} consecutive failures - skipping further geocoding for this run", consecutiveFailures);
            }
        }

        /// <summary>
        /// Loads the cache from disk on first use only.
        /// </summary>
        private async Task EnsureCacheLoadedAsync(CancellationToken cancellationToken)
        {
            if (cacheLoaded)
            {
                return;
            }

            await cacheLoadLock.WaitAsync(cancellationToken);

            try
            {
                if (!cacheLoaded)
                {
                    await geoCacheService.LoadCacheAsync(cancellationToken);
                    cacheLoaded = true;
                }
            }
            finally
            {
                cacheLoadLock.Release();
            }
        }

        /// <summary>
        /// Gets the latitude/longitude coordinate from an address string as well as the formatted address
        /// </summary>
        /// <param name="address">The address string to geocode</param>
        /// <param name="cancellationToken">A cancellation token</param>
        /// <returns>A response</returns>
        public async Task<DatumResponse<LocationAddress>> GetLocationFromAddressAsync(string address, CancellationToken cancellationToken = default)
        {
            DatumResponse<LocationAddress> response = new();

            // Normalise to a stable cache key so cosmetically-equal addresses share an entry. An empty
            // key means the address has no meaningful content, so don't waste a billed API call on it.
            var cacheKey = AddressNormaliser.NormaliseForCacheKey(address);

            if (string.IsNullOrEmpty(cacheKey))
            {
                response.Alerts.Add(new AlertModel(AlertType.Danger, "No address was supplied to geocode"));
                return response;
            }

            if (geoCacheService.TryGetFromCache(cacheKey, out var location))
            {
                response.Model = location;
                response.CacheHit = true;
                return response;
            }

            // Send the original (trimmed) address to Google - it handles messy input better than an
            // aggressively normalised key would.
            var result = await restService.GeocodeAddress(address.Trim(), cancellationToken);

            try
            {
                // Geocoding API v4 has no "status" field - success is indicated by the HTTP status code.
                if (result.Success && result.HasModel)
                {
                    var firstResult = result.Model.Results.FirstOrDefault();

                    if (firstResult != null)
                    {
                        response.Model = new LocationAddress()
                        {
                            Id = firstResult.PlaceId,
                            Address = firstResult.FormattedAddress,
                            Latitude = firstResult.Location.Latitude,
                            Longitude = firstResult.Location.Longitude
                        };

                        geoCacheService.AddToCache(cacheKey, response.Model);
                    }
                    else
                    {
                        response.Alerts.Add(new AlertModel(AlertType.Danger, $"No results found for the address: {address}"));
                    }
                }
                else
                {
                    response.Alerts.Add(new AlertModel(AlertType.Danger, $"Could not geocode {address} - Google returned {result.StatusCode}"));
                }
            }
            catch (Exception ex)
            {
                response.Alerts.Add(new AlertModel(AlertType.Danger, ex.Message));
                logger.LogError(ex, "Error geocoding {address} from Google - status code was {status}", address, result.StatusCode);
            }

            return response;
        }

        /// <summary>
        /// Loads the cache (using the configured cache service). Idempotent - only the first call hits disk.
        /// </summary>
        public async Task LoadCacheAsync(CancellationToken cancellationToken = default) => await EnsureCacheLoadedAsync(cancellationToken);

        /// <summary>
        /// Saves the cache (using the configured cache service)
        /// </summary>
        public async Task SaveCacheAsync(CancellationToken cancellationToken = default) => await geoCacheService.SaveCacheAsync(cancellationToken);
    }
}
