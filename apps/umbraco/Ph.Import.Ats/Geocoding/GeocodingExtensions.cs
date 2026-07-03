using Microsoft.Spatial;
using Ph.BasePackage.Models;
using Ph.Geocoding.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.Geocoding
{
    /// <summary>
    /// Convenience helpers that bridge the provider-neutral <see cref="IGeocodingService"/> to the
    /// Azure job location model. These live in the import wiring layer (not in <c>Ph.Geocoding</c>) so
    /// the geocoding project stays free of any job/search model dependency.
    /// </summary>
    public static class GeocodingExtensions
    {
        /// <summary>
        /// Geocodes any locations that do not already have a <see cref="AzureJobLocation.LocationPoint"/>,
        /// using the supplied selector to build the address string for each one. This is a no-op when
        /// geocoding is unavailable (disabled or unconfigured), so callers can invoke it unconditionally.
        /// </summary>
        /// <param name="geocodingService">The geocoding service</param>
        /// <param name="locations">The job locations to populate</param>
        /// <param name="addressSelector">Builds the address string to geocode for a given location</param>
        /// <param name="alerts">
        /// Optional import alert list. When supplied, geocoding activity and per-address failures are reported
        /// here so they surface in the import log and the live (SignalR) feed.
        /// </param>
        /// <param name="cancellationToken">A cancellation token</param>
        /// <remarks>
        /// A geocode failure for one location is left as a null point rather than failing the whole job -
        /// a missing coordinate is recoverable, a failed import is not. Failures are reported as Warnings,
        /// not Dangers, so they don't mark the import as failed. If the service starts failing consistently
        /// its circuit breaker trips and the remaining locations are skipped.
        /// </remarks>
        /// <summary>
        /// Geocodes any locations that do not already have a <see cref="AzureJobLocation.LocationPoint"/>,
        /// building the address string from the location's own components (<see cref="BuildAddress"/>).
        /// Use this when the default address format is fine; use the
        /// <see cref="GeocodeMissingPointsAsync(IGeocodingService, IEnumerable{AzureJobLocation}?, Func{AzureJobLocation, string}, List{AlertModel}?, CancellationToken)"/>
        /// overload when an ATS needs a bespoke format.
        /// </summary>
        public static Task GeocodeMissingPointsAsync(this IGeocodingService geocodingService,
            IEnumerable<AzureJobLocation>? locations, List<AlertModel>? alerts = null, CancellationToken cancellationToken = default)
            => geocodingService.GeocodeMissingPointsAsync(locations, BuildAddress, alerts, cancellationToken);

        /// <summary>
        /// Builds a geocoding address string from a location's components, skipping any that are blank so
        /// missing fields don't produce empty separators (e.g. "London, United Kingdom" rather than
        /// ", London, , United Kingdom, "). Postcode sits next to the region, which is the most natural
        /// disambiguating order for the geocoder.
        /// </summary>
        public static string BuildAddress(AzureJobLocation location)
        {
            ArgumentNullException.ThrowIfNull(location);

            var regionAndPostcode = string.Join(" ", new[] { location.Region, location.PostalCode }
                .Where(part => !string.IsNullOrWhiteSpace(part)));

            var parts = new[] { location.Address, location.City, regionAndPostcode, location.Country }
                .Where(part => !string.IsNullOrWhiteSpace(part));

            return string.Join(", ", parts);
        }

        public static async Task GeocodeMissingPointsAsync(this IGeocodingService geocodingService,
            IEnumerable<AzureJobLocation>? locations, Func<AzureJobLocation, string> addressSelector,
            List<AlertModel>? alerts = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(geocodingService);
            ArgumentNullException.ThrowIfNull(addressSelector);

            // Cheap gate so we don't even enumerate / build address strings when geocoding is off.
            if (locations is null || !geocodingService.IsAvailable || geocodingService.IsCircuitOpen)
            {
                return;
            }

            foreach (var location in locations)
            {
                if (location is null || location.LocationPoint is not null)
                {
                    continue;
                }

                // Stop early if the circuit tripped partway through this job's locations.
                if (geocodingService.IsCircuitOpen)
                {
                    break;
                }

                var address = addressSelector(location);

                if (string.IsNullOrWhiteSpace(address))
                {
                    continue;
                }

                var result = await geocodingService.GeocodeIfAvailableAsync(address, cancellationToken);

                if (result.HasData)
                {
                    location.LocationPoint = GeographyPoint.Create(result.Model.Latitude, result.Model.Longitude);
                }
                else if (alerts is not null)
                {
                    // Report the failure as a Warning - a missing coordinate is recoverable.
                    var detail = result.Alerts.Count > 0
                        ? string.Join("; ", result.Alerts.Select(a => a.Message))
                        : "no result returned";

                    alerts.Add(new AlertModel(AlertType.Warning, $"Could not geocode location \"{address}\": {detail}"));

                    if (geocodingService.IsCircuitOpen)
                    {
                        alerts.Add(new AlertModel(AlertType.Warning,
                            "Geocoding circuit breaker tripped after repeated failures - remaining locations will not be geocoded for this import."));
                    }
                }
            }
        }
    }
}
