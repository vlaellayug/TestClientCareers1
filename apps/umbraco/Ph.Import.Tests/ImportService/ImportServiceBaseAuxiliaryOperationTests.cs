using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using Ph.BasePackage.Email;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Import.Tests.ImportService;

/// <summary>
/// Covers the auxiliary operations on <see cref="ImportServiceBase{T, N}"/>, such as sitemap generation, lookup generation, cache clearing, and error handling.
/// </summary>
[TestClass]
public class ImportServiceBaseAuxiliaryOperationTests
{
    private Mock<IContentManagementService<TestImportContent, TestNewContent>> managementService = null!;
    private Mock<ILogger<ImportServiceBase<TestImportContent, TestNewContent>>> logger = null!;
    private Mock<ISiteMapXmlService<TestImportContent>> siteMapXmlService = null!;
    private Mock<ILookupGenerationService<TestImportContent>> lookupGenerationService = null!;
    private Mock<IDataRespositoryService<TestImportContent>> dataRepositoryService = null!;
    private Mock<IImportHubClientService> hubClientService = null!;
    private Mock<IMailService> mailService = null!;
    private Mock<IEmailBuilder> emailBuilder = null!;
    private Mock<ICacheManagementService<TestImportContent>> cacheManagementService = null!;
    private Mock<IImportLogService> importLogService = null!;
    private Mock<IEventLookupGenerationService> eventLookupGenerationService = null!;
    private Mock<IWebHostEnvironment> webHostEnvironment = null!;
    private string tempRoot = null!;

    [TestInitialize]
    public void Setup()
    {
        this.managementService = new Mock<IContentManagementService<TestImportContent, TestNewContent>>();
        this.logger = new Mock<ILogger<ImportServiceBase<TestImportContent, TestNewContent>>>();
        this.siteMapXmlService = new Mock<ISiteMapXmlService<TestImportContent>>();
        this.lookupGenerationService = new Mock<ILookupGenerationService<TestImportContent>>();
        this.dataRepositoryService = new Mock<IDataRespositoryService<TestImportContent>>();
        this.hubClientService = new Mock<IImportHubClientService>();
        this.mailService = new Mock<IMailService>();
        this.emailBuilder = new Mock<IEmailBuilder>();
        this.emailBuilder.SetupGet(x => x.EmailBody).Returns("<p>Import failure</p>");
        this.cacheManagementService = new Mock<ICacheManagementService<TestImportContent>>();
        this.importLogService = new Mock<IImportLogService>();
        this.eventLookupGenerationService = new Mock<IEventLookupGenerationService>();
        this.tempRoot = ImportTestHelpers.CreateVirtualRoot();
        this.webHostEnvironment = ImportTestHelpers.CreateEnvironment(this.tempRoot);

        this.importLogService.Setup(x => x.ConvertResponse(It.IsAny<ImportResponse>()))
            .Returns(new ImportLogEntry());
        this.importLogService.Setup(x => x.LogEntry(It.IsAny<ImportLogEntry>()))
            .Returns(Task.CompletedTask);
        this.importLogService.Setup(x => x.DeleteLogsOlderThan(It.IsAny<int>()))
            .ReturnsAsync(0);
    }

    [TestCleanup]
    public void Cleanup()
    {
        ImportTestHelpers.DeleteTempRoot(this.tempRoot);
    }

    [TestMethod]
    public async Task GenerateSitemapAsync_WhenSuccessful_AddsSuccessMessage()
    {
        var service = this.CreateService();
        service.CallBaseGenerateSitemapAsync = true;
        this.siteMapXmlService.SetupProperty(x => x.XmlFilePath, "sitemap.xml");
        this.siteMapXmlService.Setup(x => x.GenerateSiteMapAsync("https://example.com", It.IsAny<IEnumerable<TestImportContent>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteMapXmlResult { Success = true, Message = "Sitemap complete" });

        var response = new ImportResponse();
        await service.GenerateSitemapAsync([], "https://example.com", response, CancellationToken.None);

        response.Result.Messages.Should().Contain(x => x.AlertType == AlertType.Success && x.Message == "Sitemap complete");
    }

    [TestMethod]
    public async Task GenerateSitemapAsync_WhenUnsuccessful_AddsWarningMessage()
    {
        var service = this.CreateService();
        service.CallBaseGenerateSitemapAsync = true;
        this.siteMapXmlService.Setup(x => x.GenerateSiteMapAsync("https://example.com", It.IsAny<IEnumerable<TestImportContent>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SiteMapXmlResult { Success = false, Message = "Sitemap warning" });

        var response = new ImportResponse();
        await service.GenerateSitemapAsync([], "https://example.com", response, CancellationToken.None);

        response.Result.Messages.Should().Contain(x => x.AlertType == AlertType.Warning && x.Message == "Sitemap warning");
    }

    [TestMethod]
    public async Task GenerateSitemapAsync_WhenServiceThrows_AddsDangerMessage()
    {
        var service = this.CreateService();
        service.CallBaseGenerateSitemapAsync = true;
        this.siteMapXmlService.Setup(x => x.GenerateSiteMapAsync("https://example.com", It.IsAny<IEnumerable<TestImportContent>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("xml failed"));

        var response = new ImportResponse();
        await service.GenerateSitemapAsync([], "https://example.com", response, CancellationToken.None);

        response.Result.Messages.Should().Contain(x => x.AlertType == AlertType.Danger && x.Message.Contains("xml failed"));
    }

    [TestMethod]
    public async Task GenerateLookupsAsync_AppendsMessagesAndTriggersEventLookups()
    {
        var service = this.CreateService();
        service.CallBaseGenerateLookupsAsync = true;
        this.lookupGenerationService.Setup(x => x.GenerateLookupsAsync(It.IsAny<IEnumerable<TestImportContent>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new AlertModel(AlertType.Success, "Lookups generated")]);

        var response = new ImportResponse();
        await service.GenerateLookupsAsync([], response, CancellationToken.None);

        response.Result.Messages.Should().Contain(x => x.Message == "Lookups generated");
        this.eventLookupGenerationService.Verify(x => x.GenerateEventLookups(It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task ClearCachesAsync_WhenXmlFeedDirectoryExists_DeletesItAndAddsInfoMessage()
    {
        var service = this.CreateService();
        service.CallBaseClearCachesAsync = true;

        var xmlDir = this.webHostEnvironment.Object.MapPathPhDataRoot("XmlFeed");
        Directory.CreateDirectory(xmlDir);
        await File.WriteAllTextAsync(Path.Combine(xmlDir, "test.txt"), "hello", TestContext.CancellationToken);

        var response = new ImportResponse();
        await service.ClearCachesAsync(response, [], CancellationToken.None);

        Directory.Exists(xmlDir).Should().BeTrue();
        Directory.GetFiles(xmlDir).Should().BeEmpty();
        response.Result.Messages.Should().Contain(x => x.Message.Contains("Deleted the XML Feed directory"));
    }

    [TestMethod]
    public async Task HandleErrorsAsync_RaisesEventAndSendsEmail()
    {
        var service = this.CreateService(debug: false);
        var eventRaised = 0;
        service.OnImportErrorAsync += (_, _) =>
        {
            eventRaised++;
            return Task.CompletedTask;
        };

        var response = new ImportResponse();
        response.Result.Messages.Add(new AlertModel(AlertType.Danger, "Failure"));

        await service.HandleErrorsAsync(response, "https://example.com", "Something went wrong", TestContext.CancellationToken);

        eventRaised.Should().Be(1);
        this.mailService.Verify(x => x.SendEmailFromDefaultAddressAsync(It.IsAny<IEmailMessage>(), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    private TestImportService CreateService(bool debug = true)
    {
        return new TestImportService(
            this.managementService.Object,
            this.logger.Object,
            this.siteMapXmlService.Object,
            this.lookupGenerationService.Object,
            this.dataRepositoryService.Object,
            ImportTestHelpers.CreateImportConfigOptions(),
            this.hubClientService.Object,
            this.mailService.Object,
            AppCaches.NoCache,
            this.webHostEnvironment.Object,
            ImportTestHelpers.CreateHostingSettings(debug),
            this.emailBuilder.Object,
            this.cacheManagementService.Object,
            this.importLogService.Object,
            this.eventLookupGenerationService.Object);
    }

    public TestContext TestContext { get; set; }
}
