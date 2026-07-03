using Microsoft.Extensions.Options;
using Moq;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;
using Ph.EasyApply.GenericApi.Services;

namespace Ph.EasyApply.Tests.Services
{
    [TestClass]
    public class ApplicationApiOrchestratorLanguageCacheTests
    {
        [TestMethod]
        public async Task GetFormAsync_UsesConfiguredLanguageForCacheKey()
        {
            var adapter = new Mock<IApplicationProviderAdapter>();
            adapter.SetupGet(x => x.Provider).Returns(ApplicationFormProvider.Workday);
            adapter
                .Setup(x => x.GetFormAsync(It.IsAny<ApplicationFormSourceData>(), It.IsAny<ApplicationFormContentDto>(), It.IsAny<ApplicationFormRenderOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationFormResponse { FormId = "form-1", Locale = "en-GB" });

            var source = new Mock<IApplicationFormSource>();
            source.SetupGet(x => x.Provider).Returns(ApplicationFormProvider.Workday);
            source
                .Setup(x => x.GetFormSourceDataAsync(It.Is<ApplicationFormSourceRequest>(request => request.LanguageCode == "en-GB"), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationFormSourceData { Provider = ApplicationFormProvider.Workday, JobId = "abc123", LanguageCode = "en-GB" });

            var contentProvider = new Mock<IApplicationFormContentProvider>();
            contentProvider
                .Setup(x => x.GetContentAsync(It.Is<ApplicationFormContentRequest>(request => request.LanguageCode == "en-GB"), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationFormContentDto());

            var diskCache = new Mock<IApplicationFormDiskCacheService>();
            diskCache
                .Setup(x => x.GetAsync("abc123", "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ApplicationFormResponse?)null);
            diskCache
                .Setup(x => x.SetAsync("abc123", "en-GB", It.IsAny<ApplicationFormResponse>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var languageService = new Mock<IDefaultLanguageService>();
            languageService
                .Setup(x => x.GetCultureFromHeaderOrDefault("zz-ZZ, en-GB;q=0.9"))
                .Returns("en-GB");

            var sut = new ApplicationApiOrchestrator(
                [adapter.Object],
                [source.Object],
                contentProvider.Object,
                diskCache.Object,
                languageService.Object,
                Options.Create(new FeaturesConfig
                {
                    ApplicationForms = true,
                    ApplicationFormProvider = ApplicationFormProvider.Workday
                }),
                Options.Create(new ApplyConfig()));

            await sut.GetFormAsync("abc123", "zz-ZZ, en-GB;q=0.9", CancellationToken.None);

            diskCache.Verify(x => x.GetAsync("abc123", "zz-ZZ, en-GB;q=0.9", It.IsAny<CancellationToken>()), Times.Never);
            diskCache.Verify(x => x.SetAsync("abc123", "zz-ZZ, en-GB;q=0.9", It.IsAny<ApplicationFormResponse>(), It.IsAny<CancellationToken>()), Times.Never);
            diskCache.VerifyAll();
        }
    }
}
