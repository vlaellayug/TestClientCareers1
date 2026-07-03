using Microsoft.Spatial;
using Moq;
using Ph.BasePackage.Models;
using Ph.Geocoding.Models;
using Ph.Geocoding.Services;
using Ph.Import.Ats.Geocoding;
using Ph.Jobs.Contracts;

namespace Ph.Import.Tests.Geocoding
{
    [TestClass]
    public class GeocodingExtensionsTests
    {
        private static Mock<IGeocodingService> AvailableService()
        {
            var mock = new Mock<IGeocodingService>();
            mock.SetupGet(s => s.IsAvailable).Returns(true);
            return mock;
        }

        private static DatumResponse<LocationAddress> Found(double lat, double lng) =>
            new() { Model = new LocationAddress { Latitude = lat, Longitude = lng } };

        [TestMethod]
        public async Task GeocodeMissingPointsAsync_WhenUnavailable_DoesNothing()
        {
            var mock = new Mock<IGeocodingService>(MockBehavior.Strict);
            mock.SetupGet(s => s.IsAvailable).Returns(false);

            var locations = new[] { new AzureJobLocation { City = "London", Country = "UK" } };

            await mock.Object.GeocodeMissingPointsAsync(locations, _ => "London, UK");

            Assert.IsNull(locations[0].LocationPoint);
            // Strict mock: GeocodeIfAvailableAsync was never called.
            mock.Verify(s => s.GeocodeIfAvailableAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task GeocodeMissingPointsAsync_PopulatesLocationsWithoutAPoint()
        {
            var mock = AvailableService();
            mock.Setup(s => s.GeocodeIfAvailableAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Found(51.5, -0.12));

            var location = new AzureJobLocation { City = "London", Country = "UK" };

            await mock.Object.GeocodeMissingPointsAsync(new[] { location }, l => $"{l.City}, {l.Country}");

            Assert.IsNotNull(location.LocationPoint);
            Assert.AreEqual(51.5, location.LocationPoint!.Latitude);
            Assert.AreEqual(-0.12, location.LocationPoint.Longitude);
        }

        [TestMethod]
        public async Task GeocodeMissingPointsAsync_SkipsLocationsThatAlreadyHaveAPoint()
        {
            var mock = AvailableService();
            var existing = GeographyPoint.Create(1, 2);
            var location = new AzureJobLocation { City = "London", Country = "UK", LocationPoint = existing };

            await mock.Object.GeocodeMissingPointsAsync(new[] { location }, _ => "London, UK");

            Assert.AreSame(existing, location.LocationPoint, "An existing point should be left untouched");
            mock.Verify(s => s.GeocodeIfAvailableAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task GeocodeMissingPointsAsync_SkipsBlankAddresses()
        {
            var mock = AvailableService();
            var location = new AzureJobLocation();

            await mock.Object.GeocodeMissingPointsAsync(new[] { location }, _ => "   ");

            Assert.IsNull(location.LocationPoint);
            mock.Verify(s => s.GeocodeIfAvailableAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task GeocodeMissingPointsAsync_WhenNoResult_LeavesPointNull()
        {
            var mock = AvailableService();
            mock.Setup(s => s.GeocodeIfAvailableAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DatumResponse<LocationAddress>()); // no model

            var location = new AzureJobLocation { City = "Nowhere" };

            await mock.Object.GeocodeMissingPointsAsync(new[] { location }, _ => "Nowhere");

            Assert.IsNull(location.LocationPoint, "A no-result geocode should not fail; the point stays null");
        }

        [TestMethod]
        public async Task GeocodeMissingPointsAsync_WhenLocationsNull_DoesNothing()
        {
            var mock = AvailableService();

            // Should not throw.
            await mock.Object.GeocodeMissingPointsAsync(null, _ => "anything");

            mock.Verify(s => s.GeocodeIfAvailableAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task GeocodeMissingPointsAsync_WhenFailure_AddsWarningAlert()
        {
            var mock = AvailableService();
            var failed = new DatumResponse<LocationAddress>();
            failed.Alerts.Add(new AlertModel(AlertType.Danger, "Google returned Forbidden"));
            mock.Setup(s => s.GeocodeIfAvailableAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(failed);

            var alerts = new List<AlertModel>();
            var location = new AzureJobLocation { City = "Nowhere" };

            await mock.Object.GeocodeMissingPointsAsync(new[] { location }, _ => "Nowhere", alerts);

            Assert.IsNull(location.LocationPoint);
            Assert.AreEqual(1, alerts.Count);
            Assert.AreEqual(AlertType.Warning, alerts[0].AlertType, "a failed geocode must not fail the import");
            StringAssert.Contains(alerts[0].Message, "Nowhere");
            StringAssert.Contains(alerts[0].Message, "Forbidden");
        }

        [TestMethod]
        public async Task GeocodeMissingPointsAsync_WhenCircuitOpen_SkipsWithoutCalling()
        {
            var mock = new Mock<IGeocodingService>(MockBehavior.Strict);
            mock.SetupGet(s => s.IsAvailable).Returns(true);
            mock.SetupGet(s => s.IsCircuitOpen).Returns(true);

            var location = new AzureJobLocation { City = "London" };

            await mock.Object.GeocodeMissingPointsAsync(new[] { location }, _ => "London", new List<AlertModel>());

            Assert.IsNull(location.LocationPoint);
            // Strict mock: GeocodeIfAvailableAsync was never called because the circuit is open.
            mock.Verify(s => s.GeocodeIfAvailableAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public void BuildAddress_JoinsAllComponents()
        {
            var location = new AzureJobLocation
            {
                Address = "1600 Amphitheatre Pkwy",
                City = "Mountain View",
                Region = "CA",
                PostalCode = "94043",
                Country = "USA"
            };

            // Postcode sits next to the region.
            Assert.AreEqual("1600 Amphitheatre Pkwy, Mountain View, CA 94043, USA", GeocodingExtensions.BuildAddress(location));
        }

        [TestMethod]
        public void BuildAddress_SkipsBlankComponents()
        {
            // A common ATS shape: just city + country, no street/region/postcode.
            var location = new AzureJobLocation { City = "London", Country = "United Kingdom" };

            Assert.AreEqual("London, United Kingdom", GeocodingExtensions.BuildAddress(location),
                "blank components must not produce empty separators");
        }

        [TestMethod]
        public void BuildAddress_RegionWithoutPostcode_OmitsTrailingSpace()
        {
            var location = new AzureJobLocation { City = "Manchester", Region = "Greater Manchester", Country = "UK" };

            Assert.AreEqual("Manchester, Greater Manchester, UK", GeocodingExtensions.BuildAddress(location));
        }

        [TestMethod]
        public async Task GeocodeMissingPointsAsync_DefaultOverload_UsesBuiltAddress()
        {
            var mock = AvailableService();
            string? capturedAddress = null;
            mock.Setup(s => s.GeocodeIfAvailableAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, CancellationToken>((addr, _) => capturedAddress = addr)
                .ReturnsAsync(Found(51.5, -0.12));

            var location = new AzureJobLocation { City = "London", Country = "United Kingdom" };

            // No selector - the default overload builds the address from the location.
            await mock.Object.GeocodeMissingPointsAsync(new[] { location });

            Assert.AreEqual("London, United Kingdom", capturedAddress);
            Assert.IsNotNull(location.LocationPoint);
        }
    }
}
