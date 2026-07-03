using Ph.BasePackage.Core;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Models;

namespace Ph.Tests.BasePackage.Helpers
{
    [TestClass]
    public class DistanceCalculatorTests
    {
        // Helper method to create ILatLng instances
        private static LatLng CreateLatLng(double latitude, double longitude)
        {
            return new LatLng(latitude, longitude);
        }

        #region Bearing Tests

        [TestMethod]
        [DataRow(0.0, 0.0, 0.0, 90.0, 90.0)]      // From Equator, East direction
        [DataRow(0.0, 0.0, 0.0, -90.0, 270.0)]    // From Equator, West direction
        [DataRow(34.0522, -118.2437, 40.7128, -74.0060, 66.0)] // Los Angeles to New York
        [DataRow(-33.8688, 151.2093, 51.5074, -0.1278, 319.2)]  // Sydney to London (Updated)
        public void Bearing_CalculatesCorrectly(double fromLat, double fromLon, double toLat, double toLon, double expectedBearing)
        {
            // Arrange
            var from = CreateLatLng(fromLat, fromLon);
            var to = CreateLatLng(toLat, toLon);

            // Act
            double bearing = DistanceCalculator.Bearing(from, to);

            // Assert
            // Allow a small margin of error due to floating point precision
            Assert.IsLessThanOrEqualTo(1.0,
                Math.Abs(expectedBearing - bearing), $"Expected bearing between ({fromLat}, {fromLon}) and ({toLat}, {toLon}) to be approximately {expectedBearing} degrees. Actual: {bearing} degrees."
            );
        }

        [TestMethod]
        public void Bearing_FromNull_ThrowsArgumentNullException()
        {
            // Arrange
            ILatLng? from = null;
            var to = CreateLatLng(0.0, 0.0);

            // Act
            Assert.ThrowsExactly<ArgumentNullException>(() => DistanceCalculator.Bearing(from!, to));
        }

        [TestMethod]
        public void Bearing_ToNull_ThrowsArgumentNullException()
        {
            // Arrange
            var from = CreateLatLng(0.0, 0.0);
            ILatLng? to = null;

            // Act
            Assert.ThrowsExactly<ArgumentNullException>(() => DistanceCalculator.Bearing(from, to!));
        }

        #endregion

        #region DistanceBetween Tests

        [TestMethod]
        [DataRow(0.0, 0.0, 0.0, 1.0, DistanceUnit.Kilometers, 111.19)] // Equator, 1 degree longitude
        [DataRow(0.0, 0.0, 1.0, 0.0, DistanceUnit.Kilometers, 111.19)] // Equator, 1 degree latitude
        [DataRow(34.0522, -118.2437, 40.7128, -74.0060, DistanceUnit.Miles, 2445.6)] // LA to NY in miles
        [DataRow(-33.8688, 151.2093, 51.5074, -0.1278, DistanceUnit.Kilometers, 16993.93)] // Sydney to London in km
        public void DistanceBetween_CalculatesCorrectly(double fromLat, double fromLon, double toLat, double toLon, DistanceUnit unit, double expectedDistance)
        {
            // Arrange
            var pos1 = CreateLatLng(fromLat, fromLon);
            var pos2 = CreateLatLng(toLat, toLon);

            // Act
            double distance = DistanceCalculator.DistanceBetween(pos1, pos2, unit);

            // Assert
            // Allow a small margin of error due to floating point precision
            Assert.AreEqual(expectedDistance, Math.Round(distance, 1), 1.0, $"Expected distance between ({fromLat}, {fromLon}) and ({toLat}, {toLon}) to be approximately {expectedDistance} {unit}.");
        }

        [TestMethod]
        [DataRow(DistanceUnit.Miles, 3958.75587)]
        [DataRow(DistanceUnit.Kilometers, 6371)]
        [DataRow(DistanceUnit.Meters, 6371000)]
        [DataRow(DistanceUnit.NauticalMiles, 3443.89849)]
        public void DistanceBetween_UsesCorrectRadius(DistanceUnit unit, double expectedRadius)
        {
            // Arrange
            var pos1 = CreateLatLng(0.0, 0.0);
            var pos2 = CreateLatLng(0.0, 1.0); // 1 degree longitude

            // Act
            double distance = DistanceCalculator.DistanceBetween(pos1, pos2, unit);

            // Expected distance = R * deltaLon (in radians) * cos(lat)
            // At equator, cos(0) = 1, deltaLon = 1 degree = ~0.01745 radians
            double expectedDistance = expectedRadius * Math.PI / 180.0;

            // Assert
            Assert.AreEqual(expectedDistance, distance, 1.0, $"Expected radius for {unit} to be {expectedRadius}.");
        }

        [TestMethod]
        public void DistanceBetween_InvalidUnit_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            var pos1 = CreateLatLng(0.0, 0.0);
            var pos2 = CreateLatLng(1.0, 1.0);
            DistanceUnit invalidUnit = (DistanceUnit)999;

            // Act
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => DistanceCalculator.DistanceBetween(pos1, pos2, invalidUnit));
        }

        [TestMethod]
        public void DistanceBetween_Pos1Null_ThrowsArgumentNullException()
        {
            // Arrange
            ILatLng? pos1 = null;
            var pos2 = CreateLatLng(1.0, 1.0);

            // Act
            Assert.ThrowsExactly<ArgumentNullException>(() => DistanceCalculator.DistanceBetween(pos1!, pos2, DistanceUnit.Kilometers));
        }

        [TestMethod]
        public void DistanceBetween_Pos2Null_ThrowsArgumentNullException()
        {
            // Arrange
            var pos1 = CreateLatLng(1.0, 1.0);
            ILatLng? pos2 = null;

            // Act
            Assert.ThrowsExactly<ArgumentNullException>(() => DistanceCalculator.DistanceBetween(pos1, pos2!, DistanceUnit.Kilometers));
        }

        #endregion

        #region Distance Extension Method Tests

        [TestMethod]
        [DataRow(0.0, 0.0, 0.0, 1.0, 111319.5)] // 1 degree longitude in meters
        [DataRow(0.0, 0.0, 1.0, 0.0, 111319.5)] // 1 degree latitude in meters
        [DataRow(34.0522, -118.2437, 40.7128, -74.0060, 3935746.0)] // LA to NY in meters
        public void Distance_CalculatesInMetersCorrectly(double fromLat, double fromLon, double toLat, double toLon, double expectedDistanceMeters)
        {
            // Arrange
            var pos1 = CreateLatLng(fromLat, fromLon);
            var pos2 = CreateLatLng(toLat, toLon);

            // Act
            double distance = pos1.Distance(pos2);

            // Assert
            Assert.AreEqual(expectedDistanceMeters, Math.Round(distance, 1), 1000.0, $"Expected distance between ({fromLat}, {fromLon}) and ({toLat}, {toLon}) to be approximately {expectedDistanceMeters} meters.");
        }

        [TestMethod]
        public void Distance_FromNull_ThrowsArgumentNullException()
        {
            // Arrange
            ILatLng? pos1 = null;
            var pos2 = CreateLatLng(0.0, 0.0);

            // Act & Assert
            var ex = Assert.ThrowsExactly<ArgumentNullException>(() => pos1!.Distance(pos2));
            Assert.AreEqual("pos1", ex.ParamName, "Expected the exception parameter name to be 'pos1'.");
        }

        [TestMethod]
        public void Distance_ToNull_ThrowsArgumentNullException()
        {
            // Arrange
            var pos1 = CreateLatLng(0.0, 0.0);
            ILatLng? pos2 = null;

            // Act & Assert
            var ex = Assert.ThrowsExactly<ArgumentNullException>(() => pos1.Distance(pos2!));
            Assert.AreEqual("pos2", ex.ParamName, "Expected the exception parameter name to be 'pos2'.");
        }

        #endregion

        #region DistanceTo Extension Method Tests

        [TestMethod]
        [DataRow(0.0, 0.0, 0.0, 1.0, 111319.5)] // 1 degree longitude in meters
        [DataRow(0.0, 0.0, 1.0, 0.0, 111319.5)] // 1 degree latitude in meters
        [DataRow(34.0522, -118.2437, 40.7128, -74.0060, 3935746.0)] // LA to NY in meters
        public void DistanceTo_CalculatesInMetersCorrectly(double fromLat, double fromLon, double toLat, double toLon, double expectedDistanceMeters)
        {
            // Arrange
            var start = CreateLatLng(fromLat, fromLon);
            var finish = CreateLatLng(toLat, toLon);

            // Act
            var distanceValue = DistanceCalculator.DistanceTo(start, finish);

            // Assert
            Assert.AreEqual(expectedDistanceMeters, Math.Round(distanceValue.Meters, 1), 1000.0, $"Expected distance between ({fromLat}, {fromLon}) and ({toLat}, {toLon}) to be approximately {expectedDistanceMeters} meters.");
        }

        [TestMethod]
        public void DistanceTo_NullStart_ThrowsArgumentNullException()
        {
            // Arrange
            ILatLng? start = null;
            var finish = CreateLatLng(0.0, 0.0);

            // Act & Assert
            var ex = Assert.ThrowsExactly<ArgumentNullException>(() => DistanceCalculator.DistanceTo(start!, finish));
            Assert.AreEqual("start", ex.ParamName, "Expected the exception parameter name to be 'start'.");
        }

        [TestMethod]
        public void DistanceTo_NullFinish_ThrowsArgumentNullException()
        {
            // Arrange
            var start = CreateLatLng(0.0, 0.0);
            ILatLng? finish = null;

            // Act & Assert
            var ex = Assert.ThrowsExactly<ArgumentNullException>(() => DistanceCalculator.DistanceTo(start, finish!));
            Assert.AreEqual("finish", ex.ParamName, "Expected the exception parameter name to be 'finish'.");
        }

        #endregion

        #region ShortestDistanceTo Tests

        [TestMethod]
        public void ShortestDistanceTo_ReturnsMinimumDistance()
        {
            // Arrange
            var points = new List<ILatLng>
            {
                CreateLatLng(0.0, 0.0),
                CreateLatLng(10.0, 10.0),
                CreateLatLng(-10.0, -10.0)
            };
            var target = CreateLatLng(0.0, 1.0);
            double expectedDistanceMeters = 111319.5; // 1 degree longitude in meters

            // Act
            double minDistance = points.ShortestDistanceTo(target, DistanceUnit.Meters);

            // Assert
            Assert.AreEqual(expectedDistanceMeters, Math.Round(minDistance, 1), 1000.0, $"Expected minimum distance to be approximately {expectedDistanceMeters} meters.");
        }

        [TestMethod]
        public void ShortestDistanceTo_EmptyCollection_ReturnsDouble_MaxValue()
        {
            // Arrange
            var points = new List<ILatLng>();
            var target = CreateLatLng(0.0, 0.0);

            // Act
            double minDistance = points.ShortestDistanceTo(target, DistanceUnit.Meters);

            // Assert
            Assert.AreEqual(double.MaxValue, minDistance, "Expected minimum distance to be Double.MaxValue for empty collection.");
        }

        [TestMethod]
        public void ShortestDistanceTo_CollectionWithNulls_IgnoresNulls()
        {
            // Arrange
            var points = new List<ILatLng>
            {
                null!,
                CreateLatLng(0.0, 1.0),
                null!
            };
            var target = CreateLatLng(0.0, 0.0);
            double expectedDistanceMeters = 111319.5; // 1 degree longitude in meters

            // Act
            double minDistance = points.ShortestDistanceTo(target, DistanceUnit.Meters);

            // Assert
            Assert.AreEqual(expectedDistanceMeters, Math.Round(minDistance, 1), 1000.0, $"Expected minimum distance to be approximately {expectedDistanceMeters} meters, ignoring nulls.");
        }

        [TestMethod]
        public void ShortestDistanceTo_FromNull_ThrowsArgumentNullException()
        {
            // Arrange
            IEnumerable<ILatLng>? points = null;
            var target = CreateLatLng(0.0, 0.0);
            DistanceUnit unit = DistanceUnit.Meters;

            // Act
            Assert.ThrowsExactly<ArgumentNullException>(() => points!.ShortestDistanceTo(target, unit));
        }

        [TestMethod]
        public void ShortestDistanceTo_ToNull_ThrowsArgumentNullException()
        {
            // Arrange
            var points = new List<ILatLng>
            {
                CreateLatLng(0.0, 0.0)
            };
            ILatLng? target = null;
            DistanceUnit unit = DistanceUnit.Meters;

            // Act
            Assert.ThrowsExactly<ArgumentNullException>(() => points.ShortestDistanceTo(target!, unit));
        }

        #endregion

        #region FormatCoordinates Tests

        [TestMethod]
        [DataRow(51.5074, -0.1278, 2, "N51.51 W0.13")] // London
        [DataRow(-33.8688, 151.2093, 3, "S33.869 E151.209")] // Sydney
        [DataRow(0.0, 0.0, 0, "N0 W0")] // Origin
        [DataRow(90.0, 180.0, 1, "N90.0 E180.0")] // North Pole
        [DataRow(-90.0, -180.0, 1, "S90.0 W180.0")] // South Pole
        public void FormatCoordinates_ReturnsCorrectString(double latitude, double longitude, int decimals, string expected)
        {
            // Act
            string formatted = DistanceCalculator.FormatCoordinates(latitude, longitude, decimals);

            // Assert
            Assert.AreEqual(expected, formatted, $"Expected formatted coordinates for ({latitude}, {longitude}) with {decimals} decimals to be '{expected}'.");
        }

        #endregion

        #region DegreesToRadians and RadiansToDegrees Tests

        [TestMethod]
        [DataRow(0.0, 0.0)]
        [DataRow(180.0, Math.PI)]
        [DataRow(-90.0, -Math.PI / 2)]
        [DataRow(45.0, Math.PI / 4)]
        public void DegreesToRadians_CorrectlyConverts(double degrees, double expectedRadians)
        {
            // Act
            double radians = DistanceCalculator.DegreesToRadians(degrees);

            // Assert
            Assert.AreEqual(expectedRadians, radians, 1e-10, $"Expected {degrees} degrees to be {expectedRadians} radians.");
        }

        [TestMethod]
        [DataRow(0.0, 0.0)]
        [DataRow(Math.PI, 180.0)]
        [DataRow(-Math.PI / 2, -90.0)]
        [DataRow(Math.PI / 4, 45.0)]
        public void RadiansToDegrees_CorrectlyConverts(double radians, double expectedDegrees)
        {
            // Act
            double degrees = DistanceCalculator.RadiansToDegrees(radians);

            // Assert
            Assert.AreEqual(expectedDegrees, degrees, 1e-10, $"Expected {radians} radians to be {expectedDegrees} degrees.");
        }

        #endregion
    }
}
