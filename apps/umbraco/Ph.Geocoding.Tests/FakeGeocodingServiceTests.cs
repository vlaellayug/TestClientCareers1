using System.Collections.Concurrent;
using Ph.BasePackage.Models;
using Ph.Geocoding.Models;
using Ph.Geocoding.Services;

namespace Ph.Geocoding.Tests
{
    [TestClass]
    public class FakeGeocodingServiceTests
    {
        // The fake returns an error roughly 1 in 30 calls, so a few thousand iterations
        // exercises both branches many times over.
        private const int Iterations = 5000;

        private static bool IsValidLatLng(LocationAddress location) =>
            double.IsFinite(location.Latitude) && double.IsFinite(location.Longitude)
            && location.Latitude is >= -90 and <= 90
            && location.Longitude is >= -180 and <= 180;

        [TestMethod]
        public async Task GetLocationFromAddress_EverySuccessResult_IsAUsableCoordinate()
        {
            var service = new FakeGeocodingService();
            var successes = 0;

            for (var i = 0; i < Iterations; i++)
            {
                var result = await service.GetLocationFromAddressAsync($"address-{i}");

                if (!result.HasData)
                {
                    continue;
                }

                successes++;

                // Contract: a success carries a usable model, in-range coordinates, an id, and no alerts.
                Assert.IsTrue(IsValidLatLng(result.Model), $"Lat/lng out of range: {result.Model}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(result.Model.Id), "A successful result should have an id");
                Assert.AreEqual($"address-{i}", result.Model.Address, "The echoed address should match the input");
                Assert.AreEqual(0, result.Alerts.Count, "A success should carry no alerts");
                Assert.IsFalse(result.CacheHit, "The fake never serves from cache");
            }

            // Sanity: with ~29/30 success odds we must have seen the success branch.
            Assert.IsGreaterThan(0, successes, "Expected the fake to return at least some successes");
        }

        [TestMethod]
        public async Task GetLocationFromAddress_EveryErrorResult_HasNullModelAndAnAlert()
        {
            var service = new FakeGeocodingService();
            var errors = 0;

            for (var i = 0; i < Iterations; i++)
            {
                var result = await service.GetLocationFromAddressAsync($"address-{i}");

                if (result.HasData)
                {
                    continue;
                }

                errors++;

                // Contract: an error carries a null model and at least one alert describing it.
                Assert.IsNull(result.Model);
                Assert.IsGreaterThan(0, result.Alerts.Count, "An error result must carry an alert");
                Assert.IsTrue(result.Alerts.Exists(a => a.AlertType == AlertType.Warning),
                    "The fake reports failures as a Warning alert");
            }

            // With a ~1/30 error rate over 5000 iterations, seeing zero errors would be astronomically
            // unlikely and would indicate the error branch is unreachable.
            Assert.IsGreaterThan(0, errors, "Expected the fake to exercise its error branch");
        }

        [TestMethod]
        public async Task GetLocationFromAddress_UnderConcurrency_NeverProducesOutOfRangeOrNullIslandCluster()
        {
            // Hammers the shared Random from many threads. A non-thread-safe Random can corrupt its
            // internal state and start returning 0.0 repeatedly, which would surface as a cluster of
            // (0,0) "null island" coordinates or out-of-range values.
            var service = new FakeGeocodingService();
            var coordinates = new ConcurrentBag<(double Lat, double Lng)>();

            await Parallel.ForEachAsync(
                Enumerable.Range(0, 20_000),
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
                async (i, ct) =>
                {
                    var result = await service.GetLocationFromAddressAsync($"address-{i}", ct);
                    if (result.HasData)
                    {
                        Assert.IsTrue(IsValidLatLng(result.Model), $"Lat/lng out of range under concurrency: {result.Model}");
                        coordinates.Add((result.Model.Latitude, result.Model.Longitude));
                    }
                });

            Assert.IsGreaterThan(0, coordinates.Count);

            // Exact (0,0) should be vanishingly rare for genuine random doubles; a cluster of them is
            // the tell-tale sign of Random state corruption from concurrent access.
            var nullIsland = coordinates.Count(c => c.Lat == 0d && c.Lng == 0d);
            Assert.IsLessThan(5, nullIsland, $"Suspicious cluster of (0,0) coordinates ({nullIsland}) - possible Random thread-safety issue");
        }

        [TestMethod]
        public async Task LoadCacheAndSaveCache_AreNoOps()
        {
            // The fake has no cache; these should simply complete without touching disk or throwing.
            var service = new FakeGeocodingService();

            await service.LoadCacheAsync();
            await service.SaveCacheAsync();
        }
    }
}
