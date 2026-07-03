using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;

namespace Ph.Import.Tests.ManagementService;

/// <summary>
/// Verifies the external fetch and safety-threshold behavior exposed by <see cref="ManagementServiceBase{T, N}"/>.
/// </summary>
[TestClass]
public class ManagementServiceBaseExternalFetchTests
{
    private Mock<IDataRespositoryService<TestImportContent>> dataRepositoryService = null!;
    private Mock<IContentMapperService<TestImportContent, TestNewContent>> contentMapperService = null!;
    private Mock<IExternalDataService<TestNewContent>> externalDataService = null!;
    private Mock<ILogger<ManagementServiceBase<TestImportContent, TestNewContent>>> logger = null!;
    private Mock<IImportHubClientService> hubClientService = null!;
    private Mock<IHashCodeGenerator> hashCodeGenerator = null!;
    private Mock<ICacheManagementService<TestImportContent>> cacheManagementService = null!;

    [TestInitialize]
    public void Setup()
    {
        this.dataRepositoryService = new Mock<IDataRespositoryService<TestImportContent>>();
        this.contentMapperService = new Mock<IContentMapperService<TestImportContent, TestNewContent>>();
        this.externalDataService = new Mock<IExternalDataService<TestNewContent>>();
        this.logger = new Mock<ILogger<ManagementServiceBase<TestImportContent, TestNewContent>>>();
        this.hubClientService = new Mock<IImportHubClientService>();
        this.hashCodeGenerator = new Mock<IHashCodeGenerator>();
        this.cacheManagementService = new Mock<ICacheManagementService<TestImportContent>>();
    }

    [TestMethod]
    public async Task GetNewJobsWithSafetyCheckAsync_WhenDataReturned_ReturnsJobsAndAddsAlerts()
    {
        var service = this.CreateService();
        var response = new DataResponse<TestNewContent>
        {
            Data =
            [
                new TestNewContent { Identifier = "job-1", Title = "Job 1" },
                new TestNewContent { Identifier = "job-2", Title = "Job 2" }
            ]
        };
        response.Alerts.Add(new AlertModel(AlertType.Info, "Fetched new jobs"));

        this.externalDataService.Setup(x => x.GetAllNewContentAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var result = new ContentUpdateResult();
        var jobs = await service.InvokeGetNewJobsWithSafetyCheckAsync(result, cancellationToken: TestContext.CancellationToken);

        jobs.Should().HaveCount(2);
        result.Messages.Should().ContainSingle(x => x.Message == "Fetched new jobs");
    }

    [TestMethod]
    public async Task GetNewJobsWithSafetyCheckAsync_WhenBelowThreshold_ThrowsInvalidOperationException()
    {
        var service = this.CreateService(config =>
        {
            config.MinExpectedJobs = 2;
            config.AllowZeroJobs = false;
        });

        this.externalDataService.Setup(x => x.GetAllNewContentAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DataResponse<TestNewContent> { Data = [] });

        var action = () => service.InvokeGetNewJobsWithSafetyCheckAsync(new ContentUpdateResult(), cancellationToken: TestContext.CancellationToken);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*below the minimum threshold*");
    }

    [TestMethod]
    public async Task GetNewJobsWithSafetyCheckAsync_WhenAllowZeroJobsAndNoAlerts_DoesNotThrow()
    {
        var service = this.CreateService(config =>
        {
            config.MinExpectedJobs = 2;
            config.AllowZeroJobs = true;
        });

        this.externalDataService.Setup(x => x.GetAllNewContentAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DataResponse<TestNewContent> { Data = [] });

        var jobs = await service.InvokeGetNewJobsWithSafetyCheckAsync(new ContentUpdateResult(), cancellationToken: TestContext.CancellationToken);

        jobs.Should().BeEmpty();
    }

    [TestMethod]
    public async Task GetNewJobsWithSafetyCheckAsync_WhenCancelled_ThrowsOperationCanceledException()
    {
        var service = this.CreateService();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        this.externalDataService.Setup(x => x.GetAllNewContentAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException(cts.Token));

        var action = () => service.InvokeGetNewJobsWithSafetyCheckAsync(new ContentUpdateResult(), cancellationToken: cts.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    private TestManagementService CreateService(Action<ImportConfig>? configure = null)
    {
        return new TestManagementService(
            this.dataRepositoryService.Object,
            this.contentMapperService.Object,
            this.externalDataService.Object,
            ImportTestHelpers.CreateImportConfigOptions(configure),
            this.logger.Object,
            this.hubClientService.Object,
            this.hashCodeGenerator.Object,
            this.cacheManagementService.Object);
    }

    public TestContext TestContext { get; set; }
}
