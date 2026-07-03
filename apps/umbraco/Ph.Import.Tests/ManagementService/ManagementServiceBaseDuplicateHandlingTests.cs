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
/// Tests duplicate detection and raw lookup generation helpers used by <see cref="ManagementServiceBase{T, N}"/>.
/// </summary>
[TestClass]
public class ManagementServiceBaseDuplicateHandlingTests
{
    private Mock<IDataRespositoryService<TestImportContent>> dataRepositoryService = null!;
    private Mock<IContentMapperService<TestImportContent, TestNewContent>> contentMapperService = null!;
    private Mock<IExternalDataService<TestNewContent>> externalDataService = null!;
    private Mock<ILogger<ManagementServiceBase<TestImportContent, TestNewContent>>> logger = null!;
    private Mock<IImportHubClientService> hubClientService = null!;
    private Mock<IHashCodeGenerator> hashCodeGenerator = null!;
    private Mock<ICacheManagementService<TestImportContent>> cacheManagementService = null!;
    private Mock<IRawLookupGenerationService<TestNewContent>> rawLookupGenerationService = null!;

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
        this.rawLookupGenerationService = new Mock<IRawLookupGenerationService<TestNewContent>>();
    }

    [TestMethod]
    public async Task DeDuplicateNewJobsIfConfiguredAsync_WhenDisabled_ReturnsOriginalList()
    {
        var service = this.CreateService(config => config.CheckForDuplicateJobs = false);
        var jobs = new List<TestNewContent>
        {
            new() { Identifier = "A", Title = "First A" },
            new() { Identifier = "A", Title = "Second A" },
            new() { Identifier = "B", Title = "Bee" }
        };

        var result = await service.InvokeDeDuplicateNewJobsIfConfiguredAsync(jobs, x => x.Identifier, "Test", new ContentUpdateResult(), TestContext.CancellationToken);

        result.Should().HaveCount(3);
    }

    [TestMethod]
    public async Task DeDuplicateNewJobsIfConfiguredAsync_WhenEnabled_KeepsFirstPreservesOrderAndWarns()
    {
        var service = this.CreateService(config => config.CheckForDuplicateJobs = true);
        var jobs = new List<TestNewContent>
        {
            new() { Identifier = "A", Title = "First A" },
            new() { Identifier = "", Title = "Blank" },
            new() { Identifier = "A", Title = "Second A" },
            new() { Identifier = "B", Title = "Bee" }
        };
        var updateResult = new ContentUpdateResult();

        var result = await service.InvokeDeDuplicateNewJobsIfConfiguredAsync(jobs, x => x.Identifier, "Azure", updateResult, TestContext.CancellationToken);

        result.Select(x => x.Title).Should().ContainInOrder("First A", "Bee");
        updateResult.Messages.Should().ContainSingle(x => x.AlertType == AlertType.Warning && x.Message.Contains("same logical key 'A'"));
    }

    [TestMethod]
    public async Task BuildNewJobsByKeyAsync_WhenEnabled_ReturnsFirstPerKeyAndWarns()
    {
        var service = this.CreateService(config => config.CheckForDuplicateJobs = true);
        var jobs = new List<TestNewContent>
        {
            new() { Identifier = "A", Title = "First A" },
            new() { Identifier = "A", Title = "Second A" },
            new() { Identifier = "B", Title = "Bee" }
        };
        var updateResult = new ContentUpdateResult();

        var result = await service.InvokeBuildNewJobsByKeyAsync(jobs, x => x.Identifier, "Azure", updateResult, TestContext.CancellationToken);

        result.Should().HaveCount(2);
        result["A"].Title.Should().Be("First A");
        updateResult.Messages.Should().ContainSingle(x => x.AlertType == AlertType.Warning && x.Message.Contains("same logical key 'A'"));
    }

    [TestMethod]
    public async Task GenerateRawLookupsIfConfiguredAsync_WhenServiceMissing_ReturnsEmpty()
    {
        var service = this.CreateService(rawLookupGenerationService: null);

        var result = await service.InvokeGenerateRawLookupsIfConfiguredAsync(
            [new TestNewContent { Identifier = "A", Title = "First A" }], TestContext.CancellationToken);

        result.Should().BeEmpty();
    }

    [TestMethod]
    public async Task GenerateRawLookupsIfConfiguredAsync_WhenServiceRegistered_ReturnsAlerts()
    {
        var service = this.CreateService(rawLookupGenerationService: this.rawLookupGenerationService.Object);
        var expected = new List<AlertModel> { new(AlertType.Success, "Raw lookups generated") };

        this.rawLookupGenerationService.Setup(x => x.GenerateLookupsAsync(It.IsAny<IEnumerable<TestNewContent>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await service.InvokeGenerateRawLookupsIfConfiguredAsync(
            [new TestNewContent { Identifier = "A", Title = "First A" }], TestContext.CancellationToken);

        result.Should().BeEquivalentTo(expected);
    }

    private TestManagementService CreateService(Action<ImportConfig>? configure = null, IRawLookupGenerationService<TestNewContent>? rawLookupGenerationService = null)
    {
        return new TestManagementService(
            this.dataRepositoryService.Object,
            this.contentMapperService.Object,
            this.externalDataService.Object,
            ImportTestHelpers.CreateImportConfigOptions(configure),
            this.logger.Object,
            this.hubClientService.Object,
            this.hashCodeGenerator.Object,
            this.cacheManagementService.Object,
            rawLookupGenerationService);
    }

    public TestContext TestContext { get; set; }
}
