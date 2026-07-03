using FluentAssertions;
using Ph.ImageCrops.Services;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public class CropUrlBuilderTests
    {
        private const string CropUrl = "https://cdn.example.test/media/0rek0mq5/summary_800x600_q80.webp";

        [TestMethod]
        public void AppendCacheBuster_AddsVersionQueryParam()
        {
            var version = new DateTime(2026, 6, 27, 10, 0, 0, DateTimeKind.Utc);

            var result = CropUrlBuilder.AppendCacheBuster(CropUrl, version);

            result.Should().Be($"{CropUrl}?v={version.Ticks}");
        }

        [TestMethod]
        public void AppendCacheBuster_UsesAmpersand_WhenUrlAlreadyHasQuery()
        {
            var version = new DateTime(2026, 6, 27, 10, 0, 0, DateTimeKind.Utc);
            var urlWithQuery = $"{CropUrl}?foo=bar";

            var result = CropUrlBuilder.AppendCacheBuster(urlWithQuery, version);

            result.Should().Be($"{urlWithQuery}&v={version.Ticks}");
        }

        [TestMethod]
        public void AppendCacheBuster_DifferentVersions_ProduceDifferentUrls()
        {
            var oldVersion = new DateTime(2026, 6, 27, 10, 0, 0, DateTimeKind.Utc);
            var newVersion = oldVersion.AddSeconds(1);

            var oldUrl = CropUrlBuilder.AppendCacheBuster(CropUrl, oldVersion);
            var newUrl = CropUrlBuilder.AppendCacheBuster(CropUrl, newVersion);

            newUrl.Should().NotBe(oldUrl, "replacing or editing the media must change the URL to bust browser caches");
        }

        [TestMethod]
        public void AppendCacheBuster_EmptyUrl_ReturnedUnchanged()
        {
            var version = new DateTime(2026, 6, 27, 10, 0, 0, DateTimeKind.Utc);

            CropUrlBuilder.AppendCacheBuster(string.Empty, version).Should().BeEmpty();
        }
    }
}
