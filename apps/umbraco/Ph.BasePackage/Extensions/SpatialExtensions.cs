using System.Diagnostics.CodeAnalysis;
using Microsoft.Spatial;
using Ph.BasePackage.Models;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extensions for Azure / Microsoft Spatial
    /// </summary>
    /// <remarks>https://learn.microsoft.com/en-us/dotnet/api/microsoft.spatial.spatialoperations</remarks>
    public static class SpatialExtensions
    {
        /// <summary>
        /// Checks if the geography point contains a valid latitude and longitude
        /// </summary>
        /// <param name="point">The geography point</param>
        /// <returns>True if valid; otherwise false</returns>
        public static bool IsValidGeographyPoint([NotNullWhen(true)] this GeographyPoint? point)
        {
            return point != null && !point.IsEmpty && (point.Latitude != 0.0d && point.Longitude != 0.0d);
        }

        /// <summary>
        /// Tries to convert the geography point to a <see cref="LatLng"/> model
        /// </summary>
        /// <param name="point">The current point</param>
        /// <param name="latlng">The latitude / longitude</param>
        /// <returns>True if parsed; otherwise false</returns>
        public static bool TryParseAsLatitudeLongitude(this GeographyPoint? point, [NotNullWhen(true)] out LatLng? latlng)
        {
            latlng = null;

            if (point.IsValidGeographyPoint())
            {
                latlng = new LatLng(point.Latitude, point.Longitude);
                return true;
            }

            return false;
        }
    }
}
