using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Geocoding;
using Ph.Geocoding.HttpRest;
using Ph.Geocoding.Services;
using Ph.Rest;

namespace Ph.Geocoding.Tests
{
    [TestClass]
    public class GoogleGeocodingServiceGateTests
    {
        private static GoogleGeocodingService CreateService(GoogleApiConfig config, IGeoCacheService cache, HttpMessageHandler? handler = null)
        {
            var options = Options.Create(config);

            // The REST client is constructed but only exercised by tests that pass a handler - the gate
            // short-circuits before any network/cache access when geocoding is unavailable.
            var httpClient = handler is null ? new HttpClient() : new HttpClient(handler);
            var restClient = new GoogleRestClient(httpClient, NullLogger<GoogleRestClient>.Instance, options, new EmptyTokenService());
            var restService = new GeocodingRestService(restClient, options);

            return new GoogleGeocodingService(restService, cache, options, NullLogger<GoogleGeocodingService>.Instance);
        }

        /// <summary>Always returns the given status code, so every geocode attempt fails.</summary>
        private sealed class AlwaysFailsHandler(HttpStatusCode status) : HttpMessageHandler
        {
            public int CallCount { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                CallCount++;
                return Task.FromResult(new HttpResponseMessage(status));
            }
        }

        private static IGeoCacheService EmptyCache()
        {
            var mock = new Mock<IGeoCacheService>();
            // No cache hits, so every lookup falls through to the (failing) API.
            mock.Setup(c => c.LoadCacheAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new System.Collections.Concurrent.ConcurrentDictionary<string, Models.LocationAddress>());
            Models.LocationAddress? none = null;
            mock.Setup(c => c.TryGetFromCache(It.IsAny<string>(), out none)).Returns(false);
            return mock.Object;
        }

        [TestMethod]
        public void IsAvailable_ReflectsConfig()
        {
            var cache = new Mock<IGeoCacheService>().Object;

            Assert.IsTrue(CreateService(new GoogleApiConfig { Enabled = true, GeocodingApiKey = "k" }, cache).IsAvailable);
            Assert.IsFalse(CreateService(new GoogleApiConfig { Enabled = false, GeocodingApiKey = "k" }, cache).IsAvailable);
            Assert.IsFalse(CreateService(new GoogleApiConfig { Enabled = true, GeocodingApiKey = "" }, cache).IsAvailable);
        }

        [TestMethod]
        public async Task GeocodeIfAvailableAsync_WhenDisabled_ReturnsEmptyAndDoesNotTouchCache()
        {
            var cache = new Mock<IGeoCacheService>(MockBehavior.Strict);
            var service = CreateService(new GoogleApiConfig { Enabled = false, GeocodingApiKey = "k" }, cache.Object);

            var result = await service.GeocodeIfAvailableAsync("Mountain View, CA, USA");

            Assert.IsFalse(result.HasData, "A disabled geocoder must not return a coordinate");
            Assert.AreEqual(0, result.Alerts.Count);
            // Strict mock: any cache call would throw, proving the gate short-circuits before cache load.
            cache.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GeocodeIfAvailableAsync_WhenEnabledButNoKey_ReturnsEmptyAndDoesNotTouchCache()
        {
            var cache = new Mock<IGeoCacheService>(MockBehavior.Strict);
            var service = CreateService(new GoogleApiConfig { Enabled = true, GeocodingApiKey = "  " }, cache.Object);

            var result = await service.GeocodeIfAvailableAsync("Mountain View, CA, USA");

            Assert.IsFalse(result.HasData);
            cache.VerifyNoOtherCalls();
        }

        [TestMethod]
        public async Task GeocodeIfAvailableAsync_TripsCircuitAfterConsecutiveFailures()
        {
            var handler = new AlwaysFailsHandler(HttpStatusCode.Forbidden);
            var config = new GoogleApiConfig { Enabled = true, GeocodingApiKey = "k", ConsecutiveFailureThreshold = 2 };
            var service = CreateService(config, EmptyCache(), handler);

            Assert.IsFalse(service.IsCircuitOpen);

            await service.GeocodeIfAvailableAsync("addr 1");
            Assert.IsFalse(service.IsCircuitOpen, "one failure should not trip the breaker");

            await service.GeocodeIfAvailableAsync("addr 2");
            Assert.IsTrue(service.IsCircuitOpen, "the second consecutive failure should trip the breaker");

            // Once open, further calls must not hit the API.
            var callsBefore = handler.CallCount;
            var result = await service.GeocodeIfAvailableAsync("addr 3");
            Assert.IsFalse(result.HasData);
            Assert.AreEqual(callsBefore, handler.CallCount, "no API call should be made once the circuit is open");
        }

        [TestMethod]
        public async Task GeocodeIfAvailableAsync_WhenThresholdZero_BreakerDisabled()
        {
            var handler = new AlwaysFailsHandler(HttpStatusCode.Forbidden);
            var config = new GoogleApiConfig { Enabled = true, GeocodingApiKey = "k", ConsecutiveFailureThreshold = 0 };
            var service = CreateService(config, EmptyCache(), handler);

            for (var i = 0; i < 5; i++)
            {
                await service.GeocodeIfAvailableAsync($"addr {i}");
            }

            Assert.IsFalse(service.IsCircuitOpen, "a zero threshold disables the breaker");
            Assert.AreEqual(5, handler.CallCount, "every attempt should still hit the API");
        }
    }
}
