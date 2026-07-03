using System.Text.Json.Serialization;

namespace Ph.Geocoding.Models
{
    /// <summary>
    /// The response body returned by the Google Geocoding API v4 for a forward geocode request.
    /// </summary>
    /// <remarks>
    /// See https://developers.google.com/maps/documentation/geocoding/geocoding
    /// Unlike v3 there is no <c>status</c> field; the HTTP status code indicates success or failure.
    /// </remarks>
    public sealed class GeocodingResponse
    {
        [JsonPropertyName("results")]
        public List<Result> Results { get; set; } = new List<Result>();
    }

    /// <summary>
    /// A single geocoding result.
    /// </summary>
    public sealed class Result
    {
        /// <summary>
        /// The resource name for the place (e.g. <c>//places.googleapis.com/places/ChIJ...</c>).
        /// </summary>
        [JsonPropertyName("place")]
        public string Place { get; set; } = string.Empty;

        /// <summary>
        /// The place identifier (e.g. <c>ChIJ...</c>).
        /// </summary>
        [JsonPropertyName("placeId")]
        public string PlaceId { get; set; } = string.Empty;

        /// <summary>
        /// The latitude/longitude of the result.
        /// </summary>
        [JsonPropertyName("location")]
        public Location Location { get; set; } = new Location();

        /// <summary>
        /// The human-readable address of the result.
        /// </summary>
        [JsonPropertyName("formattedAddress")]
        public string FormattedAddress { get; set; } = string.Empty;

        public override string ToString() => $"{FormattedAddress} | {Location} [{PlaceId}]";
    }

    /// <summary>
    /// A latitude/longitude coordinate.
    /// </summary>
    public sealed class Location
    {
        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }

        public override string ToString() => $"({Latitude},{Longitude})";
    }
}
