using Ph.BasePackage.Models;

namespace Ph.BasePackage.Core
{
    /// <summary>
    /// Represents the interface for classes that have latitude and longitude coordinates.
    /// </summary>
    /// <remarks>
    /// See <seealso cref="LatLng"/> for a concrete example of a class that implements this
    /// </remarks>
    public interface ILatLng
    {
        /// <summary>
        /// Gets the latitude of this point
        /// </summary>
        double Latitude { get; }

        /// <summary>
        /// Gets the longitude of this point
        /// </summary>
        double Longitude { get; }
    }
}