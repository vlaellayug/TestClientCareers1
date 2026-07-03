using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using Ph.BasePackage.Email;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Import.Tests.ImportService;

/// <summary>
/// Exercises the main <see cref="ImportServiceBase{T, N}.RunImportAsync"/> flow, including success, cancellation, and fatal-error paths.
/// </summary>
[TestClass]
public class ImportServiceBaseRunImportTests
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
        this.dataRepositoryService.Setup(x => x.GetAllContent(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new TestImportContent { Id = "job-1", Identifier = "job-1" }]);
    }

    [TestCleanup]
    public void Cleanup()
    {
        ImportTestHelpers.DeleteTempRoot(this.tempRoot);
    }

    [TestMethod]
    public async Task RunImportAsync_WhenChangesDetected_RunsFollowUpStepsAndRaisesEvents()
    {
        var service = this.CreateService();
        var contentChangedRaised = 0;
        var finishRaised = 0;
        service.OnContentChangedAsync += (_, _) =>
        {
            contentChangedRaised++;
            return Task.CompletedTask;
        };
        service.OnImportFinish += (_, _) => finishRaised++;

        this.managementService.Setup(x => x.RunImportAndUpdateContentAsync(It.IsAny<ContentUpdateResult>(), true, It.IsAny<CancellationToken>(), It.IsAny<bool>(), It.IsAny<bool>()))
            .Returns<ContentUpdateResult, bool, CancellationToken, bool, bool>((result, _, _, _, _) =>
            {
                result.HasChanges = true;
                result.CreateCount = 1;
                return Task.CompletedTask;
            });

        var response = await service.RunImportAsync("https://example.com", forceUpdate: true, user: "dan", cancellationToken: TestContext.CancellationToken);

        response.Result.Force.Should().BeTrue();
        response.Result.User.Should().Be("dan");
        service.GenerateSitemapCallCount.Should().Be(1);
        service.GenerateLookupsCallCount.Should().Be(1);
        service.ClearCachesCallCount.Should().Be(1);
        service.WriteLogFileCallCount.Should().Be(1);
        contentChangedRaised.Should().Be(1);
        finishRaised.Should().Be(1);
        this.dataRepositoryService.Verify(x => x.GetAllContent(It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task RunImportAsync_WhenNoChangesDetected_SkipsFollowUpSteps()
    {
        var service = this.CreateService();
        var contentChangedRaised = 0;
        service.OnContentChangedAsync += (_, _) =>
        {
            contentChangedRaised++;
            return Task.CompletedTask;
        };

        this.managementService.Setup(x => x.RunImportAndUpdateContentAsync(It.IsAny<ContentUpdateResult>(), false, It.IsAny<CancellationToken>(), It.IsAny<bool>(), It.IsAny<bool>()))
            .Returns(Task.CompletedTask);

        var response = await service.RunImportAsync("https://example.com", cancellationToken: TestContext.CancellationToken);

        service.GenerateSitemapCallCount.Should().Be(0);
        service.GenerateLookupsCallCount.Should().Be(0);
        service.ClearCachesCallCount.Should().Be(0);
        service.WriteLogFileCallCount.Should().Be(1);
        contentChangedRaised.Should().Be(0);
        response.Result.Messages.Should().Contain(x => x.Message.Contains("There were no content changes"));
    }

    [TestMethod]
    public async Task RunImportAsync_WhenCancelled_ReturnsResponseAndWritesLog()
    {
        var service = this.CreateService();
        this.managementService.Setup(x => x.RunImportAndUpdateContentAsync(It.IsAny<ContentUpdateResult>(), false, It.IsAny<CancellationToken>(), It.IsAny<bool>(), It.IsAny<bool>()))
            .ThrowsAsync(new OperationCanceledException());

        var response = await service.RunImportAsync("https://example.com", cancellationToken: TestContext.CancellationToken);

        response.Result.Messages.Should().Contain(x => x.AlertType == AlertType.Warning && x.Message.Contains("cancelled"));
        service.WriteLogFileCallCount.Should().Be(1);
        this.hubClientService.Verify(x => x.SendErrorAlertAsync("Import was cancelled.", null, CancellationToken.None), Times.Once);
    }

    [TestMethod]
    public async Task RunImportAsync_WhenFatalException_ReturnsDangerResponseAndSendsErrorEmail()
    {
        var service = this.CreateService(debug: false);
        this.managementService.Setup(x => x.RunImportAndUpdateContentAsync(It.IsAny<ContentUpdateResult>(), false, It.IsAny<CancellationToken>(), It.IsAny<bool>(), It.IsAny<bool>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        var response = await service.RunImportAsync("https://example.com", cancellationToken: TestContext.CancellationToken);

        response.Result.Messages.Should().Contain(x => x.AlertType == AlertType.Danger && x.Message.Contains("boom"));
        service.WriteLogFileCallCount.Should().Be(1);
        this.mailService.Verify(x => x.SendEmailFromDefaultAddressAsync(It.IsAny<IEmailMessage>(), null, It.IsAny<CancellationToken>()), Times.Once);
        this.hubClientService.Verify(x => x.SendImportMessageAsync("Ph.Import Completed", It.IsAny<CancellationToken>()), Times.AtLeastOnce);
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
