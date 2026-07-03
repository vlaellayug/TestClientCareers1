using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;
using Ph.Geocoding.Models;

namespace Ph.Geocoding.Services
{
    /// <summary>
    /// A mock geocoding service that just returns random lat/lng
    /// </summary>
    public sealed class FakeGeocodingService : IGeocodingService
    {
        // Random.Shared is thread-safe; the fake is exercised concurrently during dev imports.
        private static Random Rnd => Random.Shared;

        /// <summary>
        /// The fake is always "available" so it can stand in for the real service in dev and tests.
        /// </summary>
        public bool IsAvailable => true;

        /// <summary>
        /// The fake never trips its circuit.
        /// </summary>
        public bool IsCircuitOpen => false;

        /// <inheritdoc />
        public Task<DatumResponse<LocationAddress>> GeocodeIfAvailableAsync(string address, CancellationToken cancellationToken = default)
            => GetLocationFromAddressAsync(address, cancellationToken);

        /// <summary>
        /// Returns a random lat/lng location
        /// </summary>
        /// <param name="address">The address</param>
        /// <param name="cancellationToken">A cancellation token (ignored by the fake service)</param>
        public Task<DatumResponse<LocationAddress>> GetLocationFromAddressAsync(string address, CancellationToken cancellationToken = default)
        {
            // This simulates the occasional error response

            if (Rnd.Next(0, 30) == 1)
            {
                var errorResonse = new DatumResponse<LocationAddress>()
                {
                    Model = null,
                    CacheHit = false
                };

                errorResonse.Alerts.Add(new AlertModel(AlertType.Warning, $"Could not geocode the address {address} (this is the fake service so just testing)"));

                return Task.FromResult(errorResonse);
            }

            // This simulates a random lat/lng

            var location = new LocationAddress()
            {
                Address = address,
                Id = Guid.NewGuid().ToString(),
                Latitude = Rnd.NextDouble(-90, 90),
                Longitude = Rnd.NextDouble(-180, 180)
            };

            return Task.FromResult(new DatumResponse<LocationAddress>()
            {
                Model = location,
                CacheHit = false
            });
        }

        public Task LoadCacheAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task SaveCacheAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
