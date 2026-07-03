using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;

namespace Ph.Import.Tests.CacheManagement
{
    [TestClass]
    public class CacheManagementServiceApplicationFormTests
    {
        private string tempRoot = string.Empty;
        private TestCacheManagementService sut = null!;

        [TestInitialize]
        public void SetUp()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "ph-cache-tests", Guid.NewGuid().ToString("N"));
            var contentRoot = Path.Combine(tempRoot, "ContentRoot");
            Directory.CreateDirectory(contentRoot);

            sut = new TestCacheManagementService(
                Options.Create(new ImportConfig
                {
                    IndexProvider = IndexProviderType.AzureSearch,
                    JobCacheDirectory = "JobCache",
                    LogFileDirectory = "Logs",
                    LogFileJsonName = "importLog.json",
                    ErrorEmailAddress = "test@example.com",
                    LookUpDirectory = "Lookups",
                    RunKey = "test",
                    ImportContentType = "job",
                    LookupCacheKeyPrefix = "Ph.LookUps."
                }),
                new Mock<ILogger<CacheManagementServiceBase<object>>>().Object,
                new TestWebHostEnvironment { ContentRootPath = contentRoot });
        }

        [TestCleanup]
        public void TearDown()
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }

        [TestMethod]
        public void GetAbsolutePathToCachedApplicationForm_UsesJobFolderAndLanguageToken()
        {
            var path = sut.GetAbsolutePathToCachedApplicationForm("abc123", "EN-GB");

            Assert.EndsWith(Path.Combine("PhData", "JobCache", "23", "abc123.application-form.en-gb.json"), path);
        }

        [TestMethod]
        public void GetAbsolutePathToCachedApplicationForm_UsesDefaultTokenForEmptyLanguage()
        {
            var path = sut.GetAbsolutePathToCachedApplicationForm("abc123", "");

            Assert.EndsWith(Path.Combine("PhData", "JobCache", "23", "abc123.application-form.default.json"), path);
        }

        [TestMethod]
        public async Task DeleteCachedContentAsync_DeletesAllApplicationFormVariants()
        {
            var folder = sut.CreateCacheFolder(sut.GetCacheFolderNameFor("abc123"));
            var jobPath = sut.GetPathToCachedContent("abc123", folder);
            var relatedPath = sut.GetPathToCachedRelatedContent("abc123", folder);
            var englishPath = sut.GetPathToCachedApplicationForm("abc123", folder, "en-GB");
            var frenchPath = sut.GetPathToCachedApplicationForm("abc123", folder, "fr-FR");

            await File.WriteAllTextAsync(jobPath, "{}", TestContext.CancellationToken);
            await File.WriteAllTextAsync(relatedPath, "[]", TestContext.CancellationToken);
            await File.WriteAllTextAsync(englishPath, "{}", TestContext.CancellationToken);
            await File.WriteAllTextAsync(frenchPath, "{}", TestContext.CancellationToken);

            await sut.DeleteCachedContentAsync("abc123", TestContext.CancellationToken);

            Assert.IsFalse(File.Exists(jobPath));
            Assert.IsFalse(File.Exists(relatedPath));
            Assert.IsFalse(File.Exists(englishPath));
            Assert.IsFalse(File.Exists(frenchPath));
        }

        [TestMethod]
        public void GetCachedContentIds_ExcludesApplicationFormVariants()
        {
            var folder = sut.CreateCacheFolder(sut.GetCacheFolderNameFor("abc123"));

            File.WriteAllText(sut.GetPathToCachedContent("abc123", folder), "{}");
            File.WriteAllText(sut.GetPathToCachedRelatedContent("abc123", folder), "[]");
            File.WriteAllText(sut.GetPathToCachedApplicationForm("abc123", folder, "en-GB"), "{}");
            File.WriteAllText(sut.GetPathToCachedApplicationForm("abc123", folder, "fr-FR"), "{}");

            var ids = sut.GetCachedContentIds();

            CollectionAssert.AreEqual(new[] { "abc123" }, ids);
        }

        private sealed class TestCacheManagementService : CacheManagementServiceBase<object>
        {
            public TestCacheManagementService(IOptions<ImportConfig> importConfigOpts, ILogger<CacheManagementServiceBase<object>> logger, IWebHostEnvironment webHostEnvironment)
                : base(importConfigOpts, logger, webHostEnvironment)
            {
            }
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
