using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.MockAts;
using Ph.Ats.MockAts.Drift;
using Ph.Ats.MockAts.Models;
using Ph.BasePackage.Core;
using Ph.BasePackage.Models;
using Ph.Import.Ats.FakeAts;
using Ph.SignalR.Hubs;

namespace Ph.Import.Tests.MockAts;

/// <summary>
/// Verifies the <see cref="FakeVacancyService"/> wiring of the summary-skip pipeline — the bits the calculator
/// alone can&apos;t cover. Specifically: that summaries and details share a baseline (so unchanged jobs produce
/// matching timestamps), that drift updates flow through both passes consistently, and that the
/// <see cref="MockAtsDriftConfig.SimulateSummaryFailure"/> knob surfaces a Danger alert with no data.
/// </summary>
[TestClass]
public class FakeVacancyServiceSignalsTests
{
    private static FakeVacancyService CreateService(Action<FakeAtsConfig>? configure = null)
    {
        var config = new FakeAtsConfig
        {
            NumberOfVacancies = 5, // tiny so tests run fast and assertions are tractable
            Delay = false,
            CompanyName = "TestCo",
        };
        configure?.Invoke(config);

        var hub = new Mock<IImportHubClientService>();
        return new FakeVacancyService(hub.Object, Options.Create(config));
    }

    [TestMethod]
    public async Task GetSummaries_NoDrift_ProjectsBaselineTimestamps()
    {
        var service = CreateService();

        var result = await service.GetSummariesAsync(CancellationToken.None);

        result.HasData.Should().BeTrue();
        result.Alerts.Should().BeEmpty();

        // Baseline = demos (13) + random (5) = 18 signals.
        result.Data!.Should().HaveCountGreaterThan(10);
        result.Data.Should().AllSatisfy(s =>
        {
            s.Identifier.Should().NotBeNullOrWhiteSpace();
            s.SourceUpdatedAt.Should().NotBeNull(because: "every vacancy must surface a timestamp the diff loop can compare against");
        });
    }

    [TestMethod]
    public async Task GetSummaries_DriftDisabled_MatchesGetDetailsTimestamps()
    {
        // The defining property: summary timestamps must exactly match the detail-side ISourceChangeSignal.
        // If they diverged, the diff loop would think every job had changed and bypass the optimization entirely.
        var service = CreateService();

        var summaries = (await service.GetSummariesAsync(CancellationToken.None)).Data!;
        var ids = summaries.Select(s => s.Identifier).ToArray();
        var details = (await service.GetDetailsAsync(ids, CancellationToken.None)).Data!;

        foreach (var detail in details)
        {
            var summary = summaries.Single(s => s.Identifier == detail.Identifier);
            ISourceChangeSignal signalled = detail;
            signalled.SourceUpdatedAt.Should().Be(summary.SourceUpdatedAt,
                because: $"summary and detail timestamps for {detail.Id} must match exactly when no drift is active");
        }
    }

    [TestMethod]
    public async Task GetSummaries_WithUpdateDrift_BumpsTimestampsForSomeJobs()
    {
        var noDriftService = CreateService();
        var driftService = CreateService(c =>
        {
            c.Drift.Tick = 1;
            c.Drift.UpdatePercentage = 100; // bump every eligible (non-demo) job
            c.Drift.Seed = 42;
        });

        var before = (await noDriftService.GetSummariesAsync(CancellationToken.None)).Data!;
        var after = (await driftService.GetSummariesAsync(CancellationToken.None)).Data!;

        before.Should().HaveCount(after.Count, because: "drift updates change timestamps, not the job set");

        var beforeByIdentifier = before.ToDictionary(s => s.Identifier);
        var changed = after.Count(a => beforeByIdentifier[a.Identifier].SourceUpdatedAt != a.SourceUpdatedAt);

        changed.Should().BeGreaterThan(0, because: "drift with UpdatePercentage=100 must bump at least one non-demo job");
    }

    [TestMethod]
    public async Task GetSummaries_WithAddDrift_InjectsSyntheticIds()
    {
        var service = CreateService(c =>
        {
            c.Drift.Tick = 5;
            c.Drift.AddCount = 3;
            c.Drift.Seed = 777;
        });

        var summaries = (await service.GetSummariesAsync(CancellationToken.None)).Data!;

        var synthetic = summaries.Where(s => s.Identifier.StartsWith("mock-drift-", StringComparison.Ordinal)).ToList();

        synthetic.Should().HaveCount(3);
        synthetic.Should().AllSatisfy(s => s.SourceUpdatedAt.Should().NotBeNull());
    }

    [TestMethod]
    public async Task GetSummaries_WithRemoveDrift_HidesIdsFromList()
    {
        var noDriftService = CreateService();
        var removeService = CreateService(c =>
        {
            c.Drift.Tick = 2;
            c.Drift.RemoveCount = 2;
        });

        var baseline = (await noDriftService.GetSummariesAsync(CancellationToken.None)).Data!;
        var afterRemove = (await removeService.GetSummariesAsync(CancellationToken.None)).Data!;

        afterRemove.Should().HaveCount(baseline.Count - 2, because: "two ids must be hidden from the summary list");
        var removed = baseline.Select(s => s.Identifier).Except(afterRemove.Select(s => s.Identifier)).ToList();
        removed.Should().HaveCount(2);
    }

    [TestMethod]
    public async Task GetDetails_RemovedIdIsExcluded()
    {
        // If a removed id is still requested (e.g. a stale Azure-side row), the detail fetch must skip it
        // rather than silently fabricate one. The diff loop will then treat it as deleted, which is exactly
        // the simulated outcome we want.
        var noDrift = CreateService();
        var ids = (await noDrift.GetSummariesAsync(CancellationToken.None)).Data!.Select(s => s.Identifier).ToList();

        var removeService = CreateService(c =>
        {
            c.Drift.Tick = 1;
            c.Drift.RemoveCount = ids.Count; // remove everything driftable
        });

        var details = (await removeService.GetDetailsAsync(ids, CancellationToken.None)).Data!;

        // Demos are never removed — they should still be in the detail set.
        details.Should().NotBeEmpty();
        details.Should().NotContain(d => d.Id.StartsWith("AbC", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public async Task GetDetails_EmptyIds_ShortCircuits()
    {
        var service = CreateService();

        var result = await service.GetDetailsAsync(Array.Empty<string>(), CancellationToken.None);

        result.Data!.Should().BeEmpty();
        result.Alerts.Should().BeEmpty();
    }

    [TestMethod]
    public async Task GetDetails_SyntheticAddedId_IsMaterialised()
    {
        var service = CreateService(c =>
        {
            c.Drift.Tick = 1;
            c.Drift.AddCount = 2;
            c.Drift.Seed = 555;
        });

        var summaries = (await service.GetSummariesAsync(CancellationToken.None)).Data!;
        var syntheticIds = summaries
            .Where(s => s.Identifier.StartsWith("mock-drift-", StringComparison.Ordinal))
            .Select(s => s.Identifier)
            .ToList();

        var details = (await service.GetDetailsAsync(syntheticIds, CancellationToken.None)).Data!;

        details.Should().HaveCount(syntheticIds.Count);
        details.Should().AllSatisfy(d =>
        {
            d.Id.Should().StartWith("mock-drift-");
            d.Title.Should().NotBeNullOrWhiteSpace(because: "synthetic jobs reuse the random generator so they look like real vacancies");
        });
    }

    [TestMethod]
    public async Task GetSummaries_SimulateSummaryFailure_ReturnsDangerAlertWithNoData()
    {
        // Mirrors the iCIMS/Ashby behaviour: a Danger alert means "do not trust this response" and the
        // pipeline aborts before the diff loop computes deletes. This test pins the contract for the
        // simulation knob; the abort behaviour itself is covered by ManagementServiceBaseSummarySkipTests.
        var service = CreateService(c =>
        {
            c.Drift.SimulateSummaryFailure = true;
        });

        var result = await service.GetSummariesAsync(CancellationToken.None);

        result.Alerts.Should().ContainSingle(a => a.AlertType == AlertType.Danger);
        result.Data.Should().BeNullOrEmpty();
    }

    [TestMethod]
    public async Task GetAllNewContentAsync_AppliesDriftToFullFetchPath()
    {
        // The full-fetch path (used when Force / bypass is selected) must apply drift too — otherwise a
        // Force-mode rerun would silently reconcile drift back to baseline. Verifies the Force path stays
        // consistent with what the summary-skip path sees.
        var driftService = CreateService(c =>
        {
            c.Drift.Tick = 3;
            c.Drift.UpdatePercentage = 100;
            c.Drift.Seed = 100;
        });

        var noDriftService = CreateService();

        var driftedVacancies = (await driftService.GetAllNewContentAsync(CancellationToken.None)).Data!;
        var baselineVacancies = (await noDriftService.GetAllNewContentAsync(CancellationToken.None)).Data!;

        var baselineByIdentifier = baselineVacancies.ToDictionary(v => v.Id);
        var changedCount = driftedVacancies.Count(v =>
            baselineByIdentifier.TryGetValue(v.Id, out var baseline) && baseline.UpdateDate != v.UpdateDate);

        changedCount.Should().BeGreaterThan(0, because: "GetAllNewContentAsync must propagate drift updates");
    }
}
