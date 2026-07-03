using Ph.BasePackage.Core;

namespace Ph.Geocoding.Models
{
    /// <summary>
    /// Represents a lat/lng and formatted address
    /// </summary>
    public sealed class LocationAddress : ILatLng
    {
        /// <summary>
        /// Gets the unique location identifier
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets the latitude
        /// </summary>
        public double Latitude { get; set; }

        /// <summary>
        /// Gets the longitude
        /// </summary>
        public double Longitude { get; set; }

        /// <summary>
        /// Gets the formatted address
        /// </summary>
        public string Address { get; set; } = string.Empty;

        public override string ToString() => $"({Latitude},{Longitude}) - {Address} [{Id}]";
    }
}
