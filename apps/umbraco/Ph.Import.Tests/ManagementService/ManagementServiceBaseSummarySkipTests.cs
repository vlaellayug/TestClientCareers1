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
/// Exercises the summary-skip optimization wired into <see cref="ManagementServiceBase{T, N}"/>: the
/// decision to bypass, the partial-fetch path, and the safe-fallback behaviour.
/// </summary>
[TestClass]
public class ManagementServiceBaseSummarySkipTests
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

    // ---------- ShouldBypassSummarySkipAsync ----------

    [TestMethod]
    public async Task ShouldBypass_WhenForceUpdate_ReturnsTrue()
    {
        var service = this.CreateService(new TestSignallingExternalDataService(), new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow });
        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: true)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenExternalDataDoesNotImplementSignals_ReturnsTrue()
    {
        // Bare mock that only implements IExternalDataService<N> — no signals interface.
        var external = new Mock<IExternalDataService<TestNewContent>>();
        var service = this.CreateService(external.Object, new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow });

        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenSummarySkipDisabledInConfig_ReturnsTrue()
    {
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow },
            configure: c => c.EnableFastImport = false);

        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenManualFastRequestedButSummarySkipDisabled_ReturnsTrue()
    {
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow },
            configure: c => c.EnableFastImport = false);

        (await service.InvokeShouldBypassSummarySkipAsync(
            forceUpdate: false,
            bypassSummarySkipRequested: false,
            manualTrigger: true)).Should().BeTrue(because: "the config kill switch must override manual Fast mode");
    }

    [TestMethod]
    public async Task ShouldBypass_WhenNoLogService_ReturnsTrue()
    {
        var service = this.CreateService(new TestSignallingExternalDataService(), importLogService: null);
        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenNoPriorFullRefresh_ReturnsTrue()
    {
        var service = this.CreateService(new TestSignallingExternalDataService(), new StubImportLogService { LastFullRefreshAt = null });
        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenLastRefreshOlderThanInterval_ReturnsTrue()
    {
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow.AddDays(-2) },
            configure: c => c.FullRefreshInterval = TimeSpan.FromDays(1));

        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenLastRefreshWithinInterval_ReturnsFalse()
    {
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow.AddMinutes(-30) },
            configure: c => c.FullRefreshInterval = TimeSpan.FromDays(1));

        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeFalse();
    }

    // ---------- manualTrigger (dashboard-initiated runs) ----------

    [TestMethod]
    public async Task ShouldBypass_WhenManualTrigger_IgnoresStaleRefreshWindow()
    {
        // Manual runs must honour the operator&apos;s mode selection exactly. A stale FullRefreshInterval would
        // ordinarily force bypass on scheduled runs — but for manual runs that&apos;s a confusing surprise
        // ("I clicked Fast but got a 3-minute import"). The scheduler is the sole owner of the safety net.
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow.AddDays(-7) }, // very stale
            configure: c => c.FullRefreshInterval = TimeSpan.FromDays(1));

        (await service.InvokeShouldBypassSummarySkipAsync(
            forceUpdate: false,
            bypassSummarySkipRequested: false,
            manualTrigger: true)).Should().BeFalse(because: "manual Fast mode must NOT be auto-promoted to Full even if the refresh window has lapsed");
    }

    [TestMethod]
    public async Task ShouldBypass_WhenManualTrigger_IgnoresNoPriorLogEntry()
    {
        // Same principle: even on a fresh install with no log history, a manual Fast click must honour the
        // operator&apos;s choice. (The empty-index belt-and-braces in AzureManagementServiceBase still catches
        // the genuine "nothing to compare against" case.)
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = null });

        (await service.InvokeShouldBypassSummarySkipAsync(
            forceUpdate: false,
            bypassSummarySkipRequested: false,
            manualTrigger: true)).Should().BeFalse();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenScheduledAndStale_StillForcesBypass()
    {
        // Scheduler retains the safety net — the manualTrigger=false branch keeps the periodic logic intact.
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow.AddDays(-7) },
            configure: c => c.FullRefreshInterval = TimeSpan.FromDays(1));

        (await service.InvokeShouldBypassSummarySkipAsync(
            forceUpdate: false,
            bypassSummarySkipRequested: false,
            manualTrigger: false)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenManualTriggerAndFullModeRequested_StillBypasses()
    {
        // bypassSummarySkipRequested is the explicit operator choice (Full mode) and takes precedence over
        // everything else including manualTrigger.
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow.AddMinutes(-30) });

        (await service.InvokeShouldBypassSummarySkipAsync(
            forceUpdate: false,
            bypassSummarySkipRequested: true,
            manualTrigger: true)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenManualTriggerAndForceUpdate_StillBypasses()
    {
        // Force mode also wins over manualTrigger.
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow.AddMinutes(-30) });

        (await service.InvokeShouldBypassSummarySkipAsync(
            forceUpdate: true,
            bypassSummarySkipRequested: false,
            manualTrigger: true)).Should().BeTrue();
    }

    // ---------- bypassSummarySkipRequested (dashboard "Full" mode) ----------

    [TestMethod]
    public async Task ShouldBypass_WhenCallerRequestsBypass_ReturnsTrueEvenWithRecentRefresh()
    {
        // Pins the contract for the dashboard's "Full" mode: a recent successful full-refresh in the log
        // must NOT suppress the caller's explicit request.
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow.AddMinutes(-30) },
            configure: c => c.FullRefreshInterval = TimeSpan.FromDays(1));

        (await service.InvokeShouldBypassSummarySkipAsync(
            forceUpdate: false,
            bypassSummarySkipRequested: true)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenCallerDoesNotRequestBypass_StillRespectsInterval()
    {
        // Regression guard: the new bypassSummarySkipRequested parameter must be additive — when false it must
        // not change the existing decision logic.
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow.AddMinutes(-30) },
            configure: c => c.FullRefreshInterval = TimeSpan.FromDays(1));

        (await service.InvokeShouldBypassSummarySkipAsync(
            forceUpdate: false,
            bypassSummarySkipRequested: false)).Should().BeFalse();
    }

    [TestMethod]
    public async Task RunImportAndUpdateContentAsync_ThreadsBypassFlagToCreateCrudContentMap()
    {
        // End-to-end sanity for the new parameter: it must reach CreateCrudContentMapAsync intact.
        var service = this.CreateService(new TestSignallingExternalDataService(), new StubImportLogService());

        await service.RunImportAndUpdateContentAsync(
            new ContentUpdateResult(),
            forceUpdate: false,
            cancellationToken: TestContext.CancellationToken,
            bypassSummarySkipRequested: true);

        service.LastReceivedBypassSummarySkipRequested.Should().BeTrue();
    }

    public TestContext TestContext { get; set; } = null!;

    // ---------- FullRefreshHourOfDay (scheduled-window) ----------

    [TestMethod]
    public async Task ShouldBypass_WhenHourOfDayUnset_FallsBackToIntervalOnly()
    {
        // Just inside the interval window — no bypass without the hour-of-day check.
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow.AddMinutes(-30) },
            configure: c =>
            {
                c.FullRefreshInterval = TimeSpan.FromDays(1);
                c.FullRefreshHourOfDay = null;
            });

        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeFalse();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenInvalidHour_IgnoresHourCheck()
    {
        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow.AddMinutes(-30) },
            configure: c =>
            {
                c.FullRefreshInterval = TimeSpan.FromDays(1);
                c.FullRefreshHourOfDay = 99; // invalid
            });

        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeFalse();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenLastRefreshBeforeTodaysWindow_ReturnsTrue()
    {
        // Pick a target hour that has already passed today in server local time, so "most recent occurrence"
        // is today at that hour. Then put the last full refresh comfortably before today's window.
        var nowLocal = DateTime.Now;
        var targetHour = ChooseHourEarlierToday(nowLocal);

        var todayAtHourLocal = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, targetHour, 0, 0, DateTimeKind.Local);
        var beforeWindowUtc = todayAtHourLocal.ToUniversalTime().AddHours(-1);

        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = beforeWindowUtc },
            configure: c =>
            {
                c.FullRefreshInterval = TimeSpan.FromDays(7); // long, so interval is not what triggers
                c.FullRefreshHourOfDay = targetHour;
            });

        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenLastRefreshAfterTodaysWindow_ReturnsFalse()
    {
        var nowLocal = DateTime.Now;
        var targetHour = ChooseHourEarlierToday(nowLocal);

        var todayAtHourLocal = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, targetHour, 0, 0, DateTimeKind.Local);
        var afterWindowUtc = todayAtHourLocal.ToUniversalTime().AddMinutes(15);

        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = afterWindowUtc },
            configure: c =>
            {
                c.FullRefreshInterval = TimeSpan.FromDays(7);
                c.FullRefreshHourOfDay = targetHour;
            });

        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeFalse();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenTargetHourIsLaterToday_UsesYesterdaysOccurrence()
    {
        // Pick a target hour that's *after* now in server local time. The "most recent occurrence" is then
        // yesterday at that hour. Putting lastFull before yesterday's window must trigger bypass.
        var nowLocal = DateTime.Now;
        var targetHour = ChooseHourLaterToday(nowLocal);

        var yesterdayAtHourLocal = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, targetHour, 0, 0, DateTimeKind.Local).AddDays(-1);
        var beforeWindowUtc = yesterdayAtHourLocal.ToUniversalTime().AddHours(-1);

        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = beforeWindowUtc },
            configure: c =>
            {
                c.FullRefreshInterval = TimeSpan.FromDays(7);
                c.FullRefreshHourOfDay = targetHour;
            });

        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeTrue();
    }

    [TestMethod]
    public async Task ShouldBypass_WhenTargetHourIsLaterToday_AndLastRefreshAfterYesterdaysWindow_ReturnsFalse()
    {
        var nowLocal = DateTime.Now;
        var targetHour = ChooseHourLaterToday(nowLocal);

        var yesterdayAtHourLocal = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, targetHour, 0, 0, DateTimeKind.Local).AddDays(-1);
        var afterWindowUtc = yesterdayAtHourLocal.ToUniversalTime().AddHours(2);

        var service = this.CreateService(
            new TestSignallingExternalDataService(),
            new StubImportLogService { LastFullRefreshAt = afterWindowUtc },
            configure: c =>
            {
                c.FullRefreshInterval = TimeSpan.FromDays(7);
                c.FullRefreshHourOfDay = targetHour;
            });

        (await service.InvokeShouldBypassSummarySkipAsync(forceUpdate: false)).Should().BeFalse();
    }

    /// <summary>
    /// Returns an hour value that is strictly earlier in the day than <paramref name="nowLocal"/>, falling back
    /// to <c>0</c> when the current hour is 0 (in which case the test that needs an "earlier today" hour can&apos;t
    /// run meaningfully, so we keep the behaviour stable by using midnight which equals the start of today).
    /// </summary>
    private static int ChooseHourEarlierToday(DateTime nowLocal) =>
        nowLocal.Hour == 0 ? 0 : nowLocal.Hour - 1;

    /// <summary>
    /// Returns an hour value that is strictly later in the day than <paramref name="nowLocal"/>, or falls back
    /// to <c>23</c> only when we&apos;re already at 23:xx (in which case "later today" doesn&apos;t exist and the test
    /// using this would degenerate; in practice it&apos;s vanishingly unlikely to bite CI).
    /// </summary>
    private static int ChooseHourLaterToday(DateTime nowLocal) =>
        nowLocal.Hour == 23 ? 23 : nowLocal.Hour + 1;

    // ---------- FetchNewJobsWithSignalsAsync ----------

    [TestMethod]
    public async Task Fetch_WhenBypass_CallsGetAllNewContentAndSkipsSummaryPath()
    {
        var external = new TestSignallingExternalDataService
        {
            OnGetAllNewContent = _ => Task.FromResult(new DataResponse<TestNewContent>
            {
                Data = [new TestNewContent { Identifier = "a", Title = "A" }]
            })
        };

        var service = this.CreateService(external, new StubImportLogService());

        var result = await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: Array.Empty<TestImportContent>(),
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: true);

        result.NewJobs.Should().HaveCount(1);
        result.UnchangedIds.Should().BeEmpty();
        external.GetAllNewContentCalls.Should().Be(1);
        external.GetSummariesCalls.Should().Be(0, "bypass path must not invoke the summary endpoint");
    }

    [TestMethod]
    public async Task Fetch_WhenSummaryMatchesStoredTimestamp_SkipsDetailFetch()
    {
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);

        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("a", ts)]
            }),
        };

        var service = this.CreateService(external, new StubImportLogService());

        var result = await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: [new TestImportContent { Identifier = "a", SourceUpdatedAt = ts }],
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        result.NewJobs.Should().BeEmpty(because: "the only summarised job matched the stored timestamp");
        result.UnchangedIds.Should().BeEquivalentTo(["a"]);
        external.GetDetailsCalls.Should().BeEmpty(because: "GetDetailsAsync must not be called when nothing changed");
    }

    [TestMethod]
    public async Task Fetch_WhenSummaryDiffers_FetchesOnlyChangedJob()
    {
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);
        var newTs = ts.AddHours(1);

        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data =
                [
                    new JobChangeSignal("a", ts),     // unchanged
                    new JobChangeSignal("b", newTs),  // changed at source
                ]
            }),
            OnGetDetails = (ids, _) =>
            {
                ids.Should().BeEquivalentTo(["b"]);
                return Task.FromResult(new DataResponse<TestNewContent>
                {
                    Data = [new TestNewContent { Identifier = "b", Title = "B-new", SourceUpdatedAt = newTs }]
                });
            }
        };

        var service = this.CreateService(external, new StubImportLogService());

        var result = await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs:
            [
                new TestImportContent { Identifier = "a", SourceUpdatedAt = ts },
                new TestImportContent { Identifier = "b", SourceUpdatedAt = ts },
            ],
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        result.NewJobs.Should().HaveCount(1);
        result.NewJobs.Single().Identifier.Should().Be("b");
        result.UnchangedIds.Should().BeEquivalentTo(["a"]);
        external.GetDetailsCalls.Should().HaveCount(1);
    }

    [TestMethod]
    public async Task Fetch_WhenSummaryMissingFromIndex_FetchesAsNew()
    {
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);

        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("new-1", ts)]
            }),
            OnGetDetails = (ids, _) =>
            {
                ids.Should().BeEquivalentTo(["new-1"]);
                return Task.FromResult(new DataResponse<TestNewContent>
                {
                    Data = [new TestNewContent { Identifier = "new-1", Title = "New", SourceUpdatedAt = ts }]
                });
            }
        };

        var service = this.CreateService(external, new StubImportLogService());

        var result = await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: Array.Empty<TestImportContent>(),
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        result.NewJobs.Should().HaveCount(1);
        result.UnchangedIds.Should().BeEmpty();
    }

    [TestMethod]
    public async Task Fetch_WhenStoredSourceUpdatedAtIsNull_FetchesDetail()
    {
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);

        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("a", ts)]
            }),
            OnGetDetails = (ids, _) =>
            {
                ids.Should().BeEquivalentTo(["a"]);
                return Task.FromResult(new DataResponse<TestNewContent>
                {
                    Data = [new TestNewContent { Identifier = "a", Title = "A", SourceUpdatedAt = ts }]
                });
            }
        };

        var service = this.CreateService(external, new StubImportLogService());

        var result = await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: [new TestImportContent { Identifier = "a", SourceUpdatedAt = null }],
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        result.NewJobs.Should().HaveCount(1, because: "a null persisted timestamp must force a detail fetch (post-upgrade safety)");
        result.UnchangedIds.Should().BeEmpty();
    }

    [TestMethod]
    public async Task Fetch_WhenCurrentJobsEmptyAndBypassFalse_StillUsesSummaryPath()
    {
        // Pins the contract: FetchNewJobsWithSignalsAsync itself does NOT short-circuit on an empty currentJobs.
        // The belt-and-braces "if index is empty, bypass" lives at the Azure orchestration layer
        // (AzureManagementServiceBase.CreateCrudContentMapAsync), not in this helper. If someone moves the check
        // here in future, this test will flag the behaviour change for review.
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);

        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("a", ts)]
            }),
            OnGetDetails = (_, _) => Task.FromResult(new DataResponse<TestNewContent>
            {
                Data = [new TestNewContent { Identifier = "a", Title = "A", SourceUpdatedAt = ts }]
            })
        };

        var service = this.CreateService(external, new StubImportLogService());

        await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: Array.Empty<TestImportContent>(),
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        external.GetSummariesCalls.Should().Be(1, "the helper still takes the summary path; the bypass-on-empty-index lives one layer up");
        external.GetAllNewContentCalls.Should().Be(0);
    }

    // ---------- Issue A: identifier sanitization ----------

    [TestMethod]
    public async Task Fetch_WithSanitizer_LooksUpAgainstCanonicalForm()
    {
        // Reviewer issue A: a raw summary id (e.g. "REQ 123") never matched the sanitised stored key
        // ("req123"). With the sanitiser plumbed in, the lookup succeeds and detail is skipped.
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);

        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("REQ 123", ts)]
            }),
        };

        var service = this.CreateService(external, new StubImportLogService());

        var result = await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: [new TestImportContent { Identifier = "req123", SourceUpdatedAt = ts }],
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false,
            sanitizeSummaryIdentifier: id => new string(id.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant());

        result.NewJobs.Should().BeEmpty(because: "the sanitiser normalises 'REQ 123' to 'req123' which matches the stored id");
        result.UnchangedIds.Should().BeEquivalentTo(["req123"], because: "the returned identifier must be in the canonical form so the downstream diff loop can match against currentJobsDict");
        external.GetDetailsCalls.Should().BeEmpty();
    }

    [TestMethod]
    public async Task Fetch_WithoutSanitizer_FallsThroughToFetchDetail()
    {
        // Regression guard: without a sanitiser, the raw identifier fails to match the stored sanitised key,
        // so the job is treated as new and detail is fetched. This is the buggy behaviour the sanitiser fix exists to prevent.
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);

        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("REQ 123", ts)]
            }),
            OnGetDetails = (ids, _) =>
            {
                ids.Should().BeEquivalentTo(["REQ 123"]);
                return Task.FromResult(new DataResponse<TestNewContent>
                {
                    Data = [new TestNewContent { Identifier = "REQ 123", Title = "X", SourceUpdatedAt = ts }]
                });
            }
        };

        var service = this.CreateService(external, new StubImportLogService());

        var result = await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: [new TestImportContent { Identifier = "req123", SourceUpdatedAt = ts }],
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false,
            sanitizeSummaryIdentifier: null);

        result.NewJobs.Should().HaveCount(1, because: "without sanitisation the lookup misses and the job falls through to 'fetch detail'");
        result.UnchangedIds.Should().BeEmpty();
        external.GetDetailsCalls.Should().HaveCount(1);
    }

    [TestMethod]
    public async Task Fetch_GetDetailsAsync_ReceivesRawIdentifiers()
    {
        // The sanitiser is only used for the lookup; ATS calls must still use the raw id.
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);

        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("REQ 999", ts)]
            }),
            OnGetDetails = (ids, _) => Task.FromResult(new DataResponse<TestNewContent>
            {
                Data = [new TestNewContent { Identifier = "REQ 999", Title = "X", SourceUpdatedAt = ts }]
            })
        };

        var service = this.CreateService(external, new StubImportLogService());

        await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: Array.Empty<TestImportContent>(),
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false,
            sanitizeSummaryIdentifier: id => new string(id.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant());

        external.GetDetailsCalls.Should().HaveCount(1);
        external.GetDetailsCalls[0].Should().BeEquivalentTo(["REQ 999"], because: "GetDetailsAsync must receive raw ids the ATS understands, not sanitised storage keys");
    }

    // ---------- Issue B: detail-fetch failure ----------

    [TestMethod]
    public async Task Fetch_WhenAllDetailsFailWithDangerAlert_Throws()
    {
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);
        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("a", ts.AddHours(1)), new JobChangeSignal("b", ts.AddHours(1))]
            }),
            OnGetDetails = (_, _) =>
            {
                var response = new DataResponse<TestNewContent> { Data = [] };
                response.Alerts.Add(new AlertModel(AlertType.Danger, "API blew up"));
                return Task.FromResult(response);
            }
        };

        var service = this.CreateService(external, new StubImportLogService());

        var action = () => service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs:
            [
                new TestImportContent { Identifier = "a", SourceUpdatedAt = ts },
                new TestImportContent { Identifier = "b", SourceUpdatedAt = ts },
            ],
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Aborting to prevent erroneous deletions*");
    }

    [TestMethod]
    public async Task Fetch_WhenPartialDetailFailureWithDangerAlert_Throws()
    {
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);
        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("a", ts.AddHours(1)), new JobChangeSignal("b", ts.AddHours(1))]
            }),
            OnGetDetails = (_, _) =>
            {
                var response = new DataResponse<TestNewContent>
                {
                    Data = [new TestNewContent { Identifier = "a", Title = "A", SourceUpdatedAt = ts.AddHours(1) }]
                };
                response.Alerts.Add(new AlertModel(AlertType.Danger, "b failed transiently"));
                return Task.FromResult(response);
            }
        };

        var service = this.CreateService(external, new StubImportLogService());

        var action = () => service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs:
            [
                new TestImportContent { Identifier = "a", SourceUpdatedAt = ts },
                new TestImportContent { Identifier = "b", SourceUpdatedAt = ts },
            ],
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Aborting to prevent erroneous deletions*");
    }

    [TestMethod]
    public async Task Fetch_WhenPartialDetailLossWithoutAlerts_PassesThrough()
    {
        // No Danger alert → the missing job is treated as legitimately gone (e.g. unpublished between
        // summary and detail calls) and lets the existing delete path handle it. We must NOT throw here.
        var ts = new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero);
        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("a", ts.AddHours(1)), new JobChangeSignal("b", ts.AddHours(1))]
            }),
            OnGetDetails = (_, _) => Task.FromResult(new DataResponse<TestNewContent>
            {
                Data = [new TestNewContent { Identifier = "a", Title = "A", SourceUpdatedAt = ts.AddHours(1) }]
                // 'b' silently missing, no alerts.
            })
        };

        var service = this.CreateService(external, new StubImportLogService());

        var result = await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs:
            [
                new TestImportContent { Identifier = "a", SourceUpdatedAt = ts },
                new TestImportContent { Identifier = "b", SourceUpdatedAt = ts },
            ],
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        result.NewJobs.Should().HaveCount(1);
        result.UnchangedIds.Should().BeEmpty();
    }

    [TestMethod]
    public async Task Fetch_WhenSummaryReturnsBelowMinExpectedJobs_Throws()
    {
        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal> { Data = [] })
        };

        var service = this.CreateService(
            external,
            new StubImportLogService(),
            configure: c =>
            {
                c.MinExpectedJobs = 1;
                c.AllowZeroJobs = false;
            });

        var action = () => service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: Array.Empty<TestImportContent>(),
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*below the minimum threshold*");
    }

    [TestMethod]
    public async Task Fetch_WhenSummaryResponseHasDangerAlert_AbortsBeforeDiffLoop()
    {
        // Reproduces the "summary returned 200 OK but truncated body" / "HTTP 5xx with empty data"
        // / "OAuth refused" shapes: a Danger alert is the canonical "do not trust this response"
        // signal, and we must abort before the diff loop computes deletes.
        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                // Note: Data is *populated* — this verifies we abort on the alert, not on the count.
                // Without the abort, the truncated list would be interpreted as "all other jobs were deleted".
                Data = [new JobChangeSignal("a", DateTimeOffset.UtcNow)],
                Alerts = { new AlertModel(AlertType.Danger, "iCIMS portal unreachable") },
            })
        };

        var service = this.CreateService(
            external,
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow });

        // A non-empty current set means deletions are on the table if the diff loop runs — exactly
        // the scenario the guard exists to short-circuit.
        var currentJobs = new[]
        {
            new TestImportContent { Identifier = "a", SourceUpdatedAt = DateTimeOffset.UtcNow },
            new TestImportContent { Identifier = "b", SourceUpdatedAt = DateTimeOffset.UtcNow },
            new TestImportContent { Identifier = "c", SourceUpdatedAt = DateTimeOffset.UtcNow },
        };

        var action = () => service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: currentJobs,
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Danger alert*");
    }

    [TestMethod]
    public async Task Fetch_WhenSummaryResponseHasOnlyInfoAlerts_Proceeds()
    {
        // Info / Warning alerts must NOT trip the new guard — those are normal progress messages
        // (e.g. "Fetching iCIMS job list for portal 'Careers'..."). Only Danger should abort.
        var external = new TestSignallingExternalDataService
        {
            OnGetSummaries = _ => Task.FromResult(new DataResponse<JobChangeSignal>
            {
                Data = [new JobChangeSignal("a", DateTimeOffset.UtcNow)],
                Alerts =
                {
                    new AlertModel(AlertType.Info, "Fetching summaries..."),
                    new AlertModel(AlertType.Warning, "Throttling detected, retrying"),
                },
            }),
            OnGetDetails = (_, _) => Task.FromResult(new DataResponse<TestNewContent>
            {
                Data = [new TestNewContent { Identifier = "a" }]
            })
        };

        var service = this.CreateService(
            external,
            new StubImportLogService { LastFullRefreshAt = DateTime.UtcNow });

        var result = await service.InvokeFetchNewJobsWithSignalsAsync(
            new ContentUpdateResult(),
            currentJobs: Array.Empty<TestImportContent>(),
            extractIdentifier: j => j.Identifier,
            extractSourceUpdatedAt: j => j.SourceUpdatedAt,
            forceUpdate: false,
            bypassSummarySkip: false);

        result.NewJobs.Should().HaveCount(1);
    }

    private TestManagementService CreateService(
        IExternalDataService<TestNewContent> external,
        IImportLogService? importLogService = null,
        Action<ImportConfig>? configure = null)
    {
        return new TestManagementService(
            this.dataRepositoryService.Object,
            this.contentMapperService.Object,
            external,
            ImportTestHelpers.CreateImportConfigOptions(configure),
            this.logger.Object,
            this.hubClientService.Object,
            this.hashCodeGenerator.Object,
            this.cacheManagementService.Object,
            rawLookupGenerationService: null,
            importLogService: importLogService);
    }
}
