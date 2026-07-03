using Microsoft.Extensions.Logging;
using Moq;
using Ph.EasyApply.GenericApi.Services;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.EasyApply.Tests.Services
{
    [TestClass]
    public class ApplicationFormDiskCacheServiceTests
    {
        [TestMethod]
        public async Task GetAsync_WhenCachedJsonIsMalformed_DeletesFileAndReturnsNull()
        {
            var tempFile = Path.Combine(Path.GetTempPath(), "easy-apply-cache-tests", Guid.NewGuid().ToString("N"), "form.json");
            Directory.CreateDirectory(Path.GetDirectoryName(tempFile)!);
            await File.WriteAllTextAsync(tempFile, "{not-json");

            var cacheManagementService = new Mock<ICacheManagementService<AzureJob>>();
            cacheManagementService
                .Setup(x => x.GetAbsolutePathToCachedApplicationForm("abc123", "en-gb"))
                .Returns(tempFile);

            var sut = new ApplicationFormDiskCacheService(
                [cacheManagementService.Object],
                new Mock<ILogger<ApplicationFormDiskCacheService>>().Object);

            var result = await sut.GetAsync("abc123", "en-gb", CancellationToken.None);

            Assert.IsNull(result);
            Assert.IsFalse(File.Exists(tempFile));
        }
    }
}
