using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Ph.BasePackage.Services;
using Ph.Import.Core;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;

namespace Ph.Import.Tests.ManagementService;

/// <summary>
/// Exercises the delete-cap safety guard on <see cref="ManagementServiceBase{T, N}.EnforceDeleteCapAsync"/>.
/// Catches the case where an ATS API silently returns a partial summary (pagination failure, transient outage,
/// etc.) that would otherwise be interpreted as "everything missing was deleted" and trigger a mass-delete.
/// </summary>
[TestClass]
public class ManagementServiceBaseDeleteCapTests
{
    private Mock<IDataRespositoryService<TestImportContent>> dataRepositoryService = null!;
    private Mock<IContentMapperService<TestImportContent, TestNewContent>> contentMapperService = null!;
    private Mock<ILogger<ManagementServiceBase<TestImportContent, TestNewContent>>> logger = null!;
    private Mock<IImportHubClientService> hubClientService = null!;
    private Mock<IHashCodeGenerator> hashCodeGenerator = null!;
    private Mock<ICacheManagementService<TestImportContent>> cacheManagementService = null!;

    [TestInitialize]
    public void Setup()
    {
        this.dataRepositoryService = new Mock<IDataRespositoryService<TestImportContent>>();
        this.contentMapperService = new Mock<IContentMapperService<TestImportContent, TestNewContent>>();
        this.logger = new Mock<ILogger<ManagementServiceBase<TestImportContent, TestNewContent>>>();
        this.hubClientService = new Mock<IImportHubClientService>();
        this.hashCodeGenerator = new Mock<IHashCodeGenerator>();
        this.cacheManagementService = new Mock<ICacheManagementService<TestImportContent>>();
    }

    [TestMethod]
    public async Task EnforceDeleteCap_BelowThreshold_DoesNotThrow()
    {
        var service = this.CreateService(c =>
        {
            c.MaxDeletePercentageThreshold = 25;
            c.MaxDeleteAbsoluteFloor = 10;
        });

        // 10% delete rate, threshold 25% -> proceed.
        await service.InvokeEnforceDeleteCapAsync(deleteCount: 10, currentJobsCount: 100, new ContentUpdateResult());
        // No throw -> pass.
    }

    [TestMethod]
    public async Task EnforceDeleteCap_AboveThreshold_Throws()
    {
        var service = this.CreateService(c =>
        {
            c.MaxDeletePercentageThreshold = 25;
            c.MaxDeleteAbsoluteFloor = 10;
        });

        // 40% delete rate, threshold 25% -> abort.
        var action = () => service.InvokeEnforceDeleteCapAsync(deleteCount: 40, currentJobsCount: 100, new ContentUpdateResult());

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*delete-cap*");
    }

    [TestMethod]
    public async Task EnforceDeleteCap_AtExactThreshold_DoesNotThrow()
    {
        var service = this.CreateService(c =>
        {
            c.MaxDeletePercentageThreshold = 25;
            c.MaxDeleteAbsoluteFloor = 10;
        });

        // Exactly 25% -> permitted (the check is "> threshold", not ">=").
        await service.InvokeEnforceDeleteCapAsync(deleteCount: 25, currentJobsCount: 100, new ContentUpdateResult());
    }

    [TestMethod]
    public async Task EnforceDeleteCap_BelowAbsoluteFloor_DoesNotThrow()
    {
        var service = this.CreateService(c =>
        {
            c.MaxDeletePercentageThreshold = 25;
            c.MaxDeleteAbsoluteFloor = 10;
        });

        // 5 of 9 (55%) — well above the percentage threshold — but the index is below the absolute floor.
        // Tiny tenants get a pass: deleting half of 9 jobs is a normal day, not a catastrophe.
        await service.InvokeEnforceDeleteCapAsync(deleteCount: 5, currentJobsCount: 9, new ContentUpdateResult());
    }

    [TestMethod]
    public async Task EnforceDeleteCap_ThresholdNull_DoesNotThrow()
    {
        var service = this.CreateService(c =>
        {
            c.MaxDeletePercentageThreshold = null; // explicitly disabled
            c.MaxDeleteAbsoluteFloor = 10;
        });

        // 100% deletion — the cap is disabled so this proceeds. (Configurable opt-out for trusted environments.)
        await service.InvokeEnforceDeleteCapAsync(deleteCount: 1000, currentJobsCount: 1000, new ContentUpdateResult());
    }

    [TestMethod]
    public async Task EnforceDeleteCap_ZeroDeletes_DoesNotThrow()
    {
        var service = this.CreateService(c =>
        {
            c.MaxDeletePercentageThreshold = 25;
            c.MaxDeleteAbsoluteFloor = 10;
        });

        // The common case — no deletes proposed, no work to do.
        await service.InvokeEnforceDeleteCapAsync(deleteCount: 0, currentJobsCount: 100, new ContentUpdateResult());
    }

    [TestMethod]
    public async Task EnforceDeleteCap_RecordsDangerAlertOnResult()
    {
        var service = this.CreateService(c =>
        {
            c.MaxDeletePercentageThreshold = 25;
            c.MaxDeleteAbsoluteFloor = 10;
        });

        var result = new ContentUpdateResult();
        var action = () => service.InvokeEnforceDeleteCapAsync(deleteCount: 50, currentJobsCount: 100, result);

        await action.Should().ThrowAsync<InvalidOperationException>();

        // The operator-facing record of why we aborted lands on the result so it surfaces in the dashboard log.
        result.Messages.Should().ContainSingle(m =>
            m.AlertType == Ph.BasePackage.Models.AlertType.Danger
            && m.Message.Contains("delete-cap"));
    }

    [TestMethod]
    public async Task EnforceDeleteCap_LargeIndex_UsesIntegerArithmeticSafely()
    {
        // Sanity-check the (long)deleteCount * 100L cast — should not overflow on a large index.
        var service = this.CreateService(c =>
        {
            c.MaxDeletePercentageThreshold = 25;
            c.MaxDeleteAbsoluteFloor = 10;
        });

        // 10% of an enormous index — well below threshold; should pass without overflow.
        await service.InvokeEnforceDeleteCapAsync(deleteCount: 10_000_000, currentJobsCount: 100_000_000, new ContentUpdateResult());
    }

    private TestManagementService CreateService(Action<ImportConfig>? configure = null)
    {
        return new TestManagementService(
            this.dataRepositoryService.Object,
            this.contentMapperService.Object,
            new Mock<IExternalDataService<TestNewContent>>().Object,
            ImportTestHelpers.CreateImportConfigOptions(configure),
            this.logger.Object,
            this.hubClientService.Object,
            this.hashCodeGenerator.Object,
            this.cacheManagementService.Object);
    }
}
