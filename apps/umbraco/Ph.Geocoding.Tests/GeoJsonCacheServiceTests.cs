using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Ph.Geocoding.Models;
using Ph.Geocoding.Services;

namespace Ph.Geocoding.Tests
{
    [TestClass]
    public class GeoJsonCacheServiceTests
    {
        private string tempRoot = string.Empty;
        private string contentRoot = string.Empty;
        private string cacheFilePath = string.Empty;

        // Mirrors the private constants in GeoJsonCacheService so the tests can assert on disk layout.
        private const string CacheFolder = "GeoCache";
        private const string CacheFile = "geocodingCache.json";

        [TestInitialize]
        public void Setup()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "ph-geocache-tests", Guid.NewGuid().ToString("N"));
            contentRoot = Path.Combine(tempRoot, "ContentRoot");
            Directory.CreateDirectory(contentRoot);

            // MapPathPhDataRoot resolves "../PhData" relative to the content root.
            cacheFilePath = Path.Combine(tempRoot, "PhData", CacheFolder, CacheFile);
        }

        [TestCleanup]
        public void Cleanup()
        {
            try
            {
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, recursive: true);
                }
            }
            catch
            {
                // best-effort cleanup
            }
        }

        private GeoJsonCacheService CreateService() =>
            new(new TestWebHostEnvironment { ContentRootPath = contentRoot }, NullLogger<GeoJsonCacheService>.Instance);

        private static LocationAddress SampleLocation(string id = "place-1") => new()
        {
            Id = id,
            Address = "1600 Amphitheatre Pkwy, Mountain View, CA 94043, USA",
            Latitude = 37.4224864,
            Longitude = -122.0855962
        };

        [TestMethod]
        public async Task SaveCache_PersistsToPhDataGeoCacheFolder()
        {
            var service = CreateService();
            service.AddToCache("googleplex", SampleLocation());

            await service.SaveCacheAsync();

            Assert.IsTrue(File.Exists(cacheFilePath), $"Expected cache file at {cacheFilePath}");
        }

        [TestMethod]
        public async Task SaveThenLoad_RoundTripsEntries()
        {
            var saver = CreateService();
            saver.AddToCache("googleplex", SampleLocation());
            await saver.SaveCacheAsync();

            // A fresh instance forces a real read from disk.
            var loader = CreateService();
            await loader.LoadCacheAsync(TestContext.CancellationToken);

            Assert.IsTrue(loader.TryGetFromCache("googleplex", out var location));
            Assert.AreEqual(37.4224864, location!.Latitude);
            Assert.AreEqual(-122.0855962, location.Longitude);
            Assert.AreEqual("place-1", location.Id);
        }

        [TestMethod]
        public async Task LoadCache_WhenFileCorrupt_DeletesFileAndReturnsEmpty()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(cacheFilePath)!);
            await File.WriteAllTextAsync(cacheFilePath, "{ this is not valid json ]", TestContext.CancellationToken);

            var service = CreateService();
            var result = await service.LoadCacheAsync();

            Assert.AreEqual(0, result.Count, "A corrupt cache should load as empty");
            Assert.IsFalse(File.Exists(cacheFilePath), "A corrupt cache file should be deleted so it can self-heal");
        }

        [TestMethod]
        public async Task LoadCache_WhenNoFile_ReturnsEmptyDictionary()
        {
            var service = CreateService();
            var result = await service.LoadCacheAsync();

            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public async Task SaveCache_WhenNothingLoadedOrAdded_DoesNotWriteFile()
        {
            var service = CreateService();

            await service.SaveCacheAsync();

            Assert.IsFalse(File.Exists(cacheFilePath), "An empty/unused cache must not write a literal null to disk");
        }

        [TestMethod]
        public async Task SaveCache_WhenWriteInterrupted_LeavesPreviousGoodCacheIntact()
        {
            // Write a known-good cache first.
            var first = CreateService();
            first.AddToCache("googleplex", SampleLocation("original"));
            await first.SaveCacheAsync();

            var originalBytes = await File.ReadAllBytesAsync(cacheFilePath);

            // Now attempt a save that is cancelled mid-flight. The temp-file + atomic-move design
            // means the live cache file must be untouched.
            var second = CreateService();
            second.AddToCache("googleplex", SampleLocation("updated"));

            using var cts = new CancellationTokenSource();
            cts.Cancel();

            // TaskCanceledException derives from OperationCanceledException, so allow assignable types.
            await Assert.ThrowsAsync<OperationCanceledException>(() => second.SaveCacheAsync(cts.Token));

            // Live cache file is still the original, byte-for-byte, and no stray temp file remains.
            CollectionAssert.AreEqual(originalBytes, await File.ReadAllBytesAsync(cacheFilePath));
            Assert.IsFalse(File.Exists(cacheFilePath + ".tmp"), "The temp file should not be left behind");

            // And reloading still yields the original entry, not the cancelled update.
            var loader = CreateService();
            await loader.LoadCacheAsync();
            Assert.IsTrue(loader.TryGetFromCache("googleplex", out var location));
            Assert.AreEqual("original", location!.Id);
        }

        [TestMethod]
        public async Task LoadCache_WhenCancelled_Throws()
        {
            // Need an existing file so the method actually does cancellable IO.
            var seed = CreateService();
            seed.AddToCache("googleplex", SampleLocation());
            await seed.SaveCacheAsync();

            using var cts = new CancellationTokenSource();
            cts.Cancel();

            // TaskCanceledException derives from OperationCanceledException, so allow assignable types.
            var service = CreateService();
            await Assert.ThrowsAsync<OperationCanceledException>(() => service.LoadCacheAsync(cts.Token));
        }

        [TestMethod]
        public void TryGetFromCache_WhenKeyMissing_ReturnsFalse()
        {
            var service = CreateService();
            service.AddToCache("known", SampleLocation());

            Assert.IsFalse(service.TryGetFromCache("unknown", out var location));
            Assert.IsNull(location);
        }

        [TestMethod]
        public void AddToCache_DoesNotOverwriteExistingKey()
        {
            var service = CreateService();
            service.AddToCache("key", SampleLocation("first"));
            service.AddToCache("key", SampleLocation("second"));

            Assert.IsTrue(service.TryGetFromCache("key", out var location));
            Assert.AreEqual("first", location!.Id, "AddToCache uses TryAdd semantics - the first value wins");
        }

        [TestMethod]
        public async Task DeleteCacheAsync_RemovesTheFile()
        {
            var service = CreateService();
            service.AddToCache("googleplex", SampleLocation());
            await service.SaveCacheAsync();
            Assert.IsTrue(File.Exists(cacheFilePath));

            var deleted = await service.DeleteCacheAsync();

            Assert.IsTrue(deleted);
            Assert.IsFalse(File.Exists(cacheFilePath), "The cache file should be gone after deletion");
        }

        [TestMethod]
        public async Task DeleteCacheAsync_WhenNoFile_ReturnsTrue()
        {
            var service = CreateService();

            Assert.IsTrue(await service.DeleteCacheAsync(), "Deleting a non-existent cache is a success (nothing to do)");
        }

        [TestMethod]
        public async Task DeleteCacheAsync_DropsInMemoryCopySoItIsNotResaved()
        {
            var service = CreateService();
            service.AddToCache("googleplex", SampleLocation());
            await service.SaveCacheAsync();

            await service.DeleteCacheAsync();

            // A save after delete must not resurrect the cache from a stale in-memory copy.
            await service.SaveCacheAsync();
            Assert.IsFalse(File.Exists(cacheFilePath), "SaveCache after delete must not rewrite the cleared cache");
        }

        [TestMethod]
        public void CacheDirectory_PointsAtPhDataGeoCache()
        {
            var dir = CreateService().CacheDirectory;

            StringAssert.Contains(dir, Path.Combine("PhData", CacheFolder));
        }

        private sealed class TestWebHostEnvironment : IWebHostEnvironment
        {
            public string ApplicationName { get; set; } = "Tests";

            public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();

            public string WebRootPath { get; set; } = string.Empty;

            public string EnvironmentName { get; set; } = "Development";

            public string ContentRootPath { get; set; } = string.Empty;

            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        }

        public TestContext TestContext { get; set; }
    }
}
