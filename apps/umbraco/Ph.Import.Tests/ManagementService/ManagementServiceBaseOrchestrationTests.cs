using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;

namespace Ph.Import.Tests.ManagementService;

/// <summary>
/// Covers the core orchestration behavior of <see cref="ManagementServiceBase{T, N}"/> when mapping and applying CRUD updates.
/// </summary>
[TestClass]
public class ManagementServiceBaseOrchestrationTests
{
    private Mock<IDataRespositoryService<TestImportContent>> dataRepositoryService = null!;
    private Mock<IContentMapperService<TestImportContent, TestNewContent>> contentMapperService = null!;
    private Mock<IExternalDataService<TestNewContent>> externalDataService = null!;
    private Mock<ILogger<ManagementServiceBase<TestImportContent, TestNewContent>>> logger = null!;
    private Mock<IImportHubClientService> hubClientService = null!;
    private Mock<IHashCodeGenerator> hashCodeGenerator = null!;
    private Mock<ICacheManagementService<TestImportContent>> cacheManagementService = null!;
    private TestManagementService service = null!;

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

        this.dataRepositoryService.Setup(x => x.CreateContent(It.IsAny<List<TestImportContent>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AlertModel(AlertType.Success, "Created"));

        this.service = new TestManagementService(
            this.dataRepositoryService.Object,
            this.contentMapperService.Object,
            this.externalDataService.Object,
            ImportTestHelpers.CreateImportConfigOptions(),
            this.logger.Object,
            this.hubClientService.Object,
            this.hashCodeGenerator.Object,
            this.cacheManagementService.Object);
    }

    [TestMethod]
    public async Task PerformContentUpdateAsync_NullCrudData_ReturnsDangerMessage()
    {
        var result = await this.service.PerformContentUpdateAsync(null!, TestContext.CancellationToken);

        result.HasChanges.Should().BeFalse();
        result.HasErrors.Should().BeFalse();
        result.Messages.Should().ContainSingle(x => x.AlertType == AlertType.Danger && x.Message.Contains("CRUD Data was null"));
    }

    [TestMethod]
    public async Task PerformContentUpdateAsync_WithCrudOperations_SetsCountsAndChanges()
    {
        var crudData = new ContentCrudData<TestImportContent, INewContent>();
        crudData.ContentToCreate.Add(new TestImportContent { Id = "new-1" });
        crudData.ContentToUpdate.Add(new ContentMap<TestImportContent, INewContent>(
            new TestImportContent { Id = "existing-1" },
            new TestNewContent { Identifier = "existing-1", Title = "Updated" },
            requiresUpdating: true));
        crudData.ContentToDelete.Add(new TestImportContent { Id = "delete-1" });

        var result = await this.service.PerformContentUpdateAsync(crudData, TestContext.CancellationToken);

        result.CreateCount.Should().Be(1);
        result.UpdateCount.Should().Be(1);
        result.DeleteCount.Should().Be(1);
        result.HasChanges.Should().BeTrue();
        this.service.CreateCalls.Should().Be(1);
        this.service.UpdateCalls.Should().Be(1);
        this.service.DeleteCalls.Should().Be(1);
    }

    [TestMethod]
    public async Task PerformContentUpdateAsync_WhenUpdateThrows_SetsHasErrorsAndContinues()
    {
        this.service.UpdateExistingContentAsyncHandler = (_, _, _) => throw new InvalidOperationException("Update failed");

        var crudData = new ContentCrudData<TestImportContent, INewContent>();
        crudData.ContentToUpdate.Add(new ContentMap<TestImportContent, INewContent>(
            new TestImportContent { Id = "existing-1" },
            new TestNewContent { Identifier = "existing-1" },
            requiresUpdating: true));

        var result = await this.service.PerformContentUpdateAsync(crudData, TestContext.CancellationToken);

        result.HasErrors.Should().BeTrue();
        result.Messages.Should().Contain(x => x.AlertType == AlertType.Danger && x.Message.Contains("Error updating new job content"));
    }

    [TestMethod]
    public async Task PerformContentUpdateAsync_WhenNothingToDo_LogsNoActionMessages()
    {
        var result = await this.service.PerformContentUpdateAsync(new ContentCrudData<TestImportContent, INewContent>(), TestContext.CancellationToken);

        result.Messages.Should().Contain(x => x.Message.Contains("No new job content was found to create"));
        result.Messages.Should().Contain(x => x.Message.Contains("No existing job content required updating"));
        result.Messages.Should().Contain(x => x.Message.Contains("No existing job content required deleting"));
    }

    [TestMethod]
    public async Task RunImportAndUpdateContentAsync_WhenCrudDataIsNull_StopsEarly()
    {
        this.service.CreateCrudContentMapAsyncHandler = (_, _, _) => Task.FromResult<ContentCrudData<TestImportContent, INewContent>?>(null);
        var result = new ContentUpdateResult();

        await this.service.RunImportAndUpdateContentAsync(result, forceUpdate: true, cancellationToken: TestContext.CancellationToken);

        result.Messages.Should().Contain(x => x.Message.Contains("Force update is on"));
        result.Messages.Should().Contain(x => x.AlertType == AlertType.Danger && x.Message.Contains("abandoning the import"));
        result.DateEnded.Should().BeNull();
    }

    [TestMethod]
    public async Task RunImportAndUpdateContentAsync_CopiesPerformResultOntoSuppliedResult()
    {
        var crudData = new ContentCrudData<TestImportContent, INewContent>();
        crudData.ContentToCreate.Add(new TestImportContent { Id = "new-1" });
        this.service.CreateCrudContentMapAsyncHandler = (_, _, _) => Task.FromResult<ContentCrudData<TestImportContent, INewContent>?>(crudData);

        var result = new ContentUpdateResult();

        await this.service.RunImportAndUpdateContentAsync(result, cancellationToken: TestContext.CancellationToken);

        result.CreateCount.Should().Be(1);
        result.HasChanges.Should().BeTrue();
        result.HasErrors.Should().BeFalse();
        result.DateEnded.Should().NotBeNull();
        result.Messages.Should().Contain(x => x.Message.Contains("Finished job import and sync"));
    }

    [TestMethod]
    public async Task RunImportAndUpdateContentAsync_WhenPerformThrows_SetsHasErrors()
    {
        var crudData = new ContentCrudData<TestImportContent, INewContent>();
        crudData.ContentToCreate.Add(new TestImportContent { Id = "new-1" });
        this.service.CreateCrudContentMapAsyncHandler = (_, _, _) => Task.FromResult<ContentCrudData<TestImportContent, INewContent>?>(crudData);
        this.dataRepositoryService.Setup(x => x.CreateContent(It.IsAny<List<TestImportContent>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Create blew up"));

        var result = new ContentUpdateResult();

        await this.service.RunImportAndUpdateContentAsync(result, cancellationToken: TestContext.CancellationToken);

        result.HasErrors.Should().BeTrue();
        result.Messages.Should().Contain(x => x.AlertType == AlertType.Danger && x.Message.Contains("Error creating new job content"));
    }

    public TestContext TestContext { get; set; }
}
