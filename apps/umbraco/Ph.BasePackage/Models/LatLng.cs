using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Core;
using Ph.BasePackage.Helpers;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents a latitude and longitude coordinate
    /// </summary>
    public record class LatLng : ILatLng
    {
        /// <summary>
        /// Gets the latitude of this point
        /// </summary>
        public double Latitude { get; private set; }

        /// <summary>
        /// Gets the longitude of this point
        /// </summary>
        public double Longitude { get; private set; }

        /// <summary>
        /// Creates a new latitude/longitude point
        /// </summary>
        /// <param name="latitude">Latitude (-90 to 90)</param>
        /// <param name="longitude">Longitude (-180 to 180)</param>
        /// <param name="name">The optional location name</param>
        public LatLng(double latitude, double longitude, string? name = null)
        {
            if (!IsValidLatitude(latitude))
            {
                throw new ArgumentOutOfRangeException(nameof(latitude), latitude, "The value for latitude must be between -90 and 90 inclusive.");
            }

            if (!IsValidLongitude(longitude))
            {
                throw new ArgumentOutOfRangeException(nameof(longitude), longitude, "The value for longitude must be between -180 and 180 inclusive.");
            }

            this.Latitude = latitude;
            this.Longitude = longitude;
            this.Name = name;
        }

        /// <summary>
        /// Displays the lat long as a comma-delimited string - lat,lng
        /// </summary>
        /// <returns>A string representation of the lat long</returns>
        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "{0},{1}", this.Latitude, this.Longitude);
        }

        /// <summary>
        /// Displays the lat long as a comma-delimited string - lat,lng - using the supplied format string
        /// </summary>
        /// <returns>A string representation of the lat long</returns>
        /// <remarks>See https://docs.microsoft.com/en-us/dotnet/standard/base-types/standard-numeric-format-strings </remarks>
        public string ToString(string format)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0},{1}", this.Latitude.ToString(format), this.Longitude.ToString(format));
        }

        /// <summary>
        /// Gets a default value (currently centre of USA)
        /// </summary>
        public static readonly LatLng Default = new(41.850033, -87.6500523);

        /// <summary>
        /// Optional name
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets a lat/lng from a query string. If none is found, returns null;
        /// </summary>
        /// <param name="query">The query string</param>
        /// <param name="latParam">The latitude query param</param>
        /// <param name="lngParam">The longitude query param</param>
        /// <returns>A LatLng or null if not found</returns>
        public static LatLng? FromRequest(IQueryCollection query, string latParam = "lat", string lngParam = "lng")
        {
            if (query == null)
            {
                return null;
            }

            var qs = new QueryStringHelper(query);

            var lat = qs.NullableValue<double>(latParam, formatProvider: CultureInfo.InvariantCulture);
            var lng = qs.NullableValue<double>(lngParam, formatProvider: CultureInfo.InvariantCulture);

            if (lat.HasValue && LatLng.IsValidLatitude(lat.Value) && lng.HasValue && LatLng.IsValidLongitude(lng.Value))
            {
                return new LatLng(lat.Value, lng.Value);
            }

            return null;
        }

        /// <summary>
        /// Gets a lat/lng from a query string. If none is found, returns the default value
        /// </summary>
        /// <param name="query">The query string</param>
        /// <param name="latParam">The latitude query param</param>
        /// <param name="lngParam">The longitude query param</param>
        /// <returns>A LatLng</returns>
        public static LatLng FromRequestOrDefault(IQueryCollection query, string latParam = "lat", string lngParam = "lng")
        {
            var loc = FromRequest(query, latParam, lngParam);
            return loc ?? LatLng.Default;
        }

        /// <summary>
        /// Parses a lat/lng from a string in the format "lat,lng" e.g., "54.232,-12.545"
        /// </summary>
        /// <param name="latLng">The string to parse</param>
        /// <returns>A LatLng object or null if parsing fails</returns>
        public static LatLng? Parse(string? latLng)
        {
            if (string.IsNullOrWhiteSpace(latLng))
                return null;

            if (TryParse(latLng, out LatLng? result) && result is not null)
            {
                return result;
            }

            return null;
        }

        /// <summary>
        /// Attempts to parse a latitude and longitude from a string in the format "lat,lng", e.g., "54.232,-12.545".
        /// </summary>
        /// <param name="latLng">The string to parse.</param>
        /// <param name="result">When this method returns, contains the parsed LatLng if successful; otherwise, null.</param>
        /// <returns>true if parsing was successful; otherwise, false.</returns>
        public static bool TryParse(string? latLng, out LatLng? result)
        {
            result = null;

            if (string.IsNullOrWhiteSpace(latLng))
                return false;

            // Split the string by comma without removing empty entries
            var parts = latLng.Split(',', StringSplitOptions.TrimEntries);

            // Ensure exactly two parts
            if (parts.Length != 2)
                return false;

            // Ensure neither part is empty
            if (string.IsNullOrEmpty(parts[0]) || string.IsNullOrEmpty(parts[1]))
                return false;

            // Attempt to parse latitude and longitude using invariant culture
            bool isLatParsed = double.TryParse(parts[0], NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double lat);
            bool isLngParsed = double.TryParse(parts[1], NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double lng);

            if (isLatParsed && isLngParsed && LatLng.IsValidLatitude(lat) && LatLng.IsValidLongitude(lng))
            {
                result = new LatLng(lat, lng);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Determins whether the given latitude value falls within the valid range (-90 to +90)
        /// </summary>
        /// <param name="lat">The latitude</param>
        /// <returns>True if it does; otherwise false</returns>
        public static bool IsValidLatitude(double lat)
        {
            return lat >= -90 && lat <= 90;
        }

        /// <summary>
        /// Determins whether the given longitude value falls within the valid range (-180 to +180)
        /// </summary>
        /// <param name="lng">The longitude</param>
        /// <returns>True if it does; otherwise false</returns>
        public static bool IsValidLongitude(double lng)
        {
            return lng >= -180 && lng <= 180;
        }

        /// <summary>
        /// Determines whether the given lat/lng are with valid range
        /// </summary>
        /// <param name="lat">Latitude</param>
        /// <param name="lng">The longitude</param>
        /// <returns>True if both are valid; otherwise false</returns>
        [MemberNotNullWhen(returnValue: true, nameof(Latitude), nameof(Longitude))]
        public static bool IsValid([NotNullWhen(true)] double? lat, [NotNullWhen(true)] double? lng)
        {
            if (lat == null || lng == null) return false;

            return IsValidLatitude(lat.Value) && IsValidLongitude(lng.Value);
        }

        /// <summary>
        /// Determines whether the given lat/lng are with valid range
        /// </summary>
        /// <param name="lat">Latitude</param>
        /// <param name="lng">The longitude</param>
        /// <returns>True if both are valid; otherwise false</returns>
        [MemberNotNullWhen(returnValue: true, nameof(Latitude), nameof(Longitude))]
        public static bool IsValid([NotNullWhen(true)] ILatLng? ll)
        {
            if (ll == null) return false;

            return IsValidLatitude(ll.Latitude) && IsValidLongitude(ll.Longitude);
        }
    }
}