using Ph.BasePackage.Core;
using Ph.BasePackage.Models;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Library class for geo-mathematical and distance calculations
    /// </summary>
    public static class DistanceCalculator
    {
        private const double EARTH_RADIUS_METERS = 6371000;
        private const double EARTH_RADIUS_MILES = 3958.75587;
        private const double EARTH_RADIUS_KILOMETERS = 6371;
        private const double EARTH_RADIUS_NAUTICAL_MILES = 3443.89849;

        /// <summary>
        /// Returns the bearing in degrees between two points.
        /// North = 0, East = 90, South = 180, West = 270.
        /// </summary>
        /// <param name="from">Starting Lat/Long</param>
        /// <param name="to">Finish Lat/Long</param>
        /// <returns>The angle in degrees</returns>
        public static double Bearing(ILatLng from, ILatLng to)
        {
            ArgumentNullException.ThrowIfNull(from);
            ArgumentNullException.ThrowIfNull(to);

            double lat1 = DegreesToRadians(from.Latitude);
            double lon1 = DegreesToRadians(from.Longitude);
            double lat2 = DegreesToRadians(to.Latitude);
            double lon2 = DegreesToRadians(to.Longitude);

            // Compute the angle using the standard bearing formula
            double deltaLon = lon2 - lon1;
            double y = Math.Sin(deltaLon) * Math.Cos(lat2);
            double x = Math.Cos(lat1) * Math.Sin(lat2) -
                       Math.Sin(lat1) * Math.Cos(lat2) * Math.Cos(deltaLon);
            double angle = Math.Atan2(y, x);
            if (angle < 0.0)
            {
                angle += 2.0 * Math.PI;
            }

            // Convert radians to degrees
            angle = RadiansToDegrees(angle);

            return angle;
        }

        /// <summary>
        /// Gets the bearing between this ILatLng and another point
        /// </summary>
        /// <returns>The angle in degrees</returns>
        public static double BearingTo(this ILatLng from, ILatLng to)
        {
            return Bearing(from, to);
        }

        /// <summary>
        /// Calculates the straight-line distance between two positions using the Haversine Formula
        /// </summary>
        /// <param name="pos1">The first lat/lng position</param>
        /// <param name="pos2">The second lat/lng position</param>
        /// <param name="unit">The distance unit required</param>
        /// <returns>The distance between the two points (using the supplied distance unit)</returns>
        /// <remarks>
        /// Based on code found at http://megocode3.wordpress.com/2008/02/05/haversine-formula-in-c/ which was converted to C#
        /// </remarks>
        public static double DistanceBetween(ILatLng pos1, ILatLng pos2, DistanceUnit unit)
        {
            ArgumentNullException.ThrowIfNull(pos1);
            ArgumentNullException.ThrowIfNull(pos2);

            var R = unit switch
            {
                DistanceUnit.Miles => EARTH_RADIUS_MILES,
                DistanceUnit.Kilometers => EARTH_RADIUS_KILOMETERS,
                DistanceUnit.Meters => EARTH_RADIUS_METERS,
                DistanceUnit.NauticalMiles => EARTH_RADIUS_NAUTICAL_MILES,
                _ => throw new ArgumentOutOfRangeException(nameof(unit), "Unrecognised DistanceUnit"),
            };
            return CalculateDistance(pos1, pos2, R);
        }

        /// <summary>
        /// Calculates the straight-line distance between two positions using the Haversine Formula
        /// </summary>
        /// <param name="pos1">The first lat/lng position</param>
        /// <param name="pos2">The second lat/lng position</param>
        /// <returns>A Distance object that represents the distance using different units</returns>
        public static DistanceValue DistanceBetween(ILatLng pos1, ILatLng pos2)
        {
            ArgumentNullException.ThrowIfNull(pos1);
            ArgumentNullException.ThrowIfNull(pos2);

            double meters = CalculateDistance(pos1, pos2, EARTH_RADIUS_METERS);
            return new DistanceValue(meters);
        }

        /// <summary>
        /// Gets the distance in meters between this point and the lat/lng
        /// </summary>
        /// <param name="pos1">The current position</param>
        /// <param name="pos2">The position to calculate</param>
        /// <returns>Distance in meters</returns>
        public static double Distance(this ILatLng pos1, ILatLng pos2)
        {
            ArgumentNullException.ThrowIfNull(pos1);
            ArgumentNullException.ThrowIfNull(pos2);

            return CalculateDistance(pos1, pos2, EARTH_RADIUS_METERS);
        }

        /// <summary>
        /// Calculates the straight-line distance between this position and another position using the Haversine Formula
        /// </summary>
        /// <param name="start">The start position</param>
        /// <param name="finish">The end position</param>
        /// <returns>A Distance object that represents the distance using different units</returns>
        public static DistanceValue DistanceTo(this ILatLng start, ILatLng finish)
        {
            ArgumentNullException.ThrowIfNull(start);
            ArgumentNullException.ThrowIfNull(finish);

            return DistanceBetween(start, finish);
        }

        private static double CalculateDistance(ILatLng pos1, ILatLng pos2, double R)
        {
            double dLat = DegreesToRadians(pos2.Latitude - pos1.Latitude);
            double dLon = DegreesToRadians(pos2.Longitude - pos1.Longitude);
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(pos1.Latitude)) *
                Math.Cos(DegreesToRadians(pos2.Latitude)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            double c = 2 * Math.Asin(Math.Min(1, Math.Sqrt(a)));
            double d = R * c;

            return d;
        }

        /// <summary>
        /// Calculates the straight-line distance between this position and another position using a particular DistanceUnit
        /// </summary>
        /// <param name="from">The position to calculate the distance from</param>
        /// <param name="to">The position to calculate the distance to</param>
        /// <param name="unit">The unit of distance to return the result of the calculation in</param>
        /// <returns>A distance using the selected DistanceUnit </returns>
        public static double DistanceTo(this ILatLng from, ILatLng to, DistanceUnit unit)
        {
            ArgumentNullException.ThrowIfNull(from);
            ArgumentNullException.ThrowIfNull(to);

            return DistanceBetween(from, to, unit);
        }

        /// <summary>
        /// Gets the shortest distance from a list of latlngs to a single latlng
        /// </summary>
        /// <param name="from">A list of one or more latlngs</param>
        /// <param name="to">The latlng to</param>
        /// <param name="unit">The unit of distance</param>
        /// <returns>The shortest distance</returns>
        public static double ShortestDistanceTo(this IEnumerable<ILatLng> from, ILatLng to, DistanceUnit unit)
        {
            ArgumentNullException.ThrowIfNull(from);
            ArgumentNullException.ThrowIfNull(to);

            double min = double.MaxValue;

            foreach (var latlng in from)
            {
                if (latlng == null) continue; // Optionally skip null entries
                var tmp = DistanceBetween(latlng, to, unit);

                if (tmp < min)
                {
                    min = tmp;
                }
            }

            return min;
        }

        /// <summary>
        /// Converts to a bearing style string
        /// </summary>
        /// <param name="latitude">The latitude in degrees</param>
        /// <param name="longitude">The longitude in degrees</param>
        /// <param name="decimals">The number of decimal places</param>
        /// <returns>A bearing style string</returns>
        public static string FormatCoordinates(double latitude, double longitude, int decimals)
        {
            bool isNorth = latitude >= 0;
            bool isWest = longitude <= 0;
            latitude = Math.Abs(latitude);
            longitude = Math.Abs(longitude);

            // Create a format string based on the number of decimals
            string formatString = "F" + decimals;

            // Round the coordinates to the specified number of decimals
            double multiplier = Math.Pow(10, decimals);
            double roundedLat = Math.Round(latitude * multiplier) / multiplier;
            double roundedLon = Math.Round(longitude * multiplier) / multiplier;

            // Format the rounded values with fixed decimal places
            string formattedLat = roundedLat.ToString(formatString);
            string formattedLon = roundedLon.ToString(formatString);

            return $"{(isNorth ? "N" : "S")}{formattedLat} {(isWest ? "W" : "E")}{formattedLon}";
        }


        /// <summary>
        /// Converts degrees to radians
        /// </summary>
        /// <param name="deg">Degrees</param>
        /// <returns>Radians</returns>
        public static double DegreesToRadians(double deg)
        {
            return deg * (Math.PI / 180.0);
        }

        /// <summary>
        /// Converts radians to decimal degrees
        /// </summary>
        /// <param name="rad">Radians</param>
        /// <returns>Degrees</returns>
        public static double RadiansToDegrees(double rad)
        {
            return rad * (180.0 / Math.PI);
        }
    }
}
