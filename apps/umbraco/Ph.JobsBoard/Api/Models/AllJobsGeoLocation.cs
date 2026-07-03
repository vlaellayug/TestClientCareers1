using System.Text.Json.Serialization;
using Ph.Jobs.Contracts;

namespace Ph.JobsBoard.Api.Models
{
    /// <summary>
    /// Location model for the geo jobs endpoint.
    /// Coordinates use GeoJSON format (longitude first) to match the SDK's JobLocation.LocationPoint
    /// shape — the frontend map helper (buildJobLocationMarkers) reads coordinates[0]/[1] directly.
    /// </summary>
    public sealed class AllJobsGeoLocation
    {
        public string Identifier { get; set; } = string.Empty;
        public string? City { get; set; }
        public string? Region { get; set; }
        public string? Country { get; set; }
        public string? CountryCode { get; set; }

        /// <summary>
        /// GeoJSON Point — null when no coordinates are available for this location.
        /// Matches the SDK JobLocation.LocationPoint shape: { type, coordinates: [longitude, latitude] }
        /// </summary>
        [JsonPropertyName("locationPoint")]
        public GeoJsonPoint? LocationPoint { get; set; }

        public static AllJobsGeoLocation FromAzureJobLocation(AzureJobLocation location)
        {
            GeoJsonPoint? point = null;
            if (location.LocationPoint != null)
            {
                // GeoJSON convention: longitude first, then latitude
                point = new GeoJsonPoint([location.LocationPoint.Longitude, location.LocationPoint.Latitude]);
            }

            return new AllJobsGeoLocation
            {
                Identifier = location.Identifier,
                City = location.City,
                Region = location.Region,
                Country = location.Country,
                CountryCode = location.CountryCode,
                LocationPoint = point
            };
        }
    }

    /// <summary>
    /// GeoJSON Point geometry, matching the SDK's LocationPoint shape.
    /// </summary>
    public sealed class GeoJsonPoint
    {
        [JsonPropertyName("type")]
        public string Type => "Point";

        /// <summary>
        /// [longitude, latitude] — GeoJSON / WGS-84 convention.
        /// </summary>
        [JsonPropertyName("coordinates")]
        public double[] Coordinates { get; }

        public GeoJsonPoint(double[] coordinates)
        {
            Coordinates = coordinates;
        }
    }
}
