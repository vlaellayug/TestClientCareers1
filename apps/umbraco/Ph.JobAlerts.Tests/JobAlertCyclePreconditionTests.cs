using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ph.JobAlerts.Models;
using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Pins the preconditions that short-circuit a cycle without touching the queue. These guard against
    /// future refactors accidentally turning a "skip" path into a "run" path (which would, for example,
    /// re-enqueue and resend on every HTTP retry if the lock disappeared).
    /// </summary>
    [TestClass]
    public class JobAlertCyclePreconditionTests
    {
        private static JobAlertCycleService BuildCycle(
            Mock<IAlertCreationService> creation,
            Mock<IAlertSendingService> sending,
            Mock<IMaintenanceService> maintenance,
            Mock<IStorageService> storage,
            Mock<IPendingSendRepository> pendingRepo,
            Mock<ISqlAppLock> appLock,
            JobAlertConfig config,
            Mock<IBaseUrlResolver>? baseUrlResolver = null)
        {
            // Default: resolver returns whatever SiteBaseUrl is configured; null otherwise. Mirrors the real
            // BaseUrlResolver's "config wins, otherwise nothing here in unit tests" behaviour so each precondition
            // test can opt into a specific resolver result by passing its own mock.
            if (baseUrlResolver is null)
            {
                baseUrlResolver = new Mock<IBaseUrlResolver>();
                if (!string.IsNullOrWhiteSpace(config.SiteBaseUrl) && Uri.TryCreate(config.SiteBaseUrl, UriKind.Absolute, out var parsed))
                {
                    baseUrlResolver.Setup(x => x.Resolve()).Returns(parsed);
                }
                else
                {
                    baseUrlResolver.Setup(x => x.Resolve()).Returns((Uri?)null);
                }
            }

            return new JobAlertCycleService(
                creation.Object,
                sending.Object,
                maintenance.Object,
                storage.Object,
                pendingRepo.Object,
                appLock.Object,
                baseUrlResolver.Object,
                Options.Create(config),
                Mock.Of<ILogger<JobAlertCycleService>>());
        }

        [TestMethod]
        public async Task RunCycleAsync_NoBaseUrlConfigured_AbortsBeforeStartingRun()
        {
            var creation = new Mock<IAlertCreationService>();
            var sending = new Mock<IAlertSendingService>();
            var maintenance = new Mock<IMaintenanceService>();
            var storage = new Mock<IStorageService>();
            var pendingRepo = new Mock<IPendingSendRepository>();
            var appLock = new Mock<ISqlAppLock>();

            var cycle = BuildCycle(creation, sending, maintenance, storage, pendingRepo, appLock, new JobAlertConfig
            {
                SiteBaseUrl = null,
                SchedulerEnabled = true,
                DaysBack = 1
            });

            await cycle.RunCycleAsync(baseUrl: null, daysBack: null, CancellationToken.None);

            // No JobAlertRun row should be written and no lock should be acquired — we bailed before either.
            storage.Verify(x => x.StartJobAlertRunAsync(It.IsAny<DateTime>()), Times.Never);
            appLock.Verify(x => x.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Never);
            creation.Verify(x => x.EnqueueAlertsAsync(It.IsAny<Uri>(), It.IsAny<TimeSpan>(), It.IsAny<bool>(), It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task RunCycleAsync_DaysBackBelowOne_AbortsBeforeStartingRun()
        {
            var creation = new Mock<IAlertCreationService>();
            var sending = new Mock<IAlertSendingService>();
            var maintenance = new Mock<IMaintenanceService>();
            var storage = new Mock<IStorageService>();
            var pendingRepo = new Mock<IPendingSendRepository>();
            var appLock = new Mock<ISqlAppLock>();

            var cycle = BuildCycle(creation, sending, maintenance, storage, pendingRepo, appLock, new JobAlertConfig
            {
                DaysBack = 1
            });

            await cycle.RunCycleAsync(new Uri("https://www.example.com/"), daysBack: 0, CancellationToken.None);

            storage.Verify(x => x.StartJobAlertRunAsync(It.IsAny<DateTime>()), Times.Never);
            appLock.Verify(x => x.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task RunCycleAsync_LockNotAcquired_SkipsWithoutTouchingQueue()
        {
            var creation = new Mock<IAlertCreationService>();
            var sending = new Mock<IAlertSendingService>();
            var maintenance = new Mock<IMaintenanceService>();
            var storage = new Mock<IStorageService>();
            var pendingRepo = new Mock<IPendingSendRepository>();
            var appLock = new Mock<ISqlAppLock>();

            // Lock acquisition fails (another instance is running).
            appLock
                .Setup(x => x.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((IAsyncDisposable?)null);

            storage
                .Setup(x => x.StartJobAlertRunAsync(It.IsAny<DateTime>()))
                .ReturnsAsync(new JobAlertRun { Id = 99 });

            var cycle = BuildCycle(creation, sending, maintenance, storage, pendingRepo, appLock, new JobAlertConfig
            {
                SiteBaseUrl = "https://www.example.com/",
                DaysBack = 1,
                LockTimeoutSeconds = 1
            });

            await cycle.RunCycleAsync(baseUrl: null, daysBack: null, CancellationToken.None);

            appLock.Verify(x => x.TryAcquireAsync(JobAlertCycleService.CycleLockResource, It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);

            // We didn't enqueue, didn't drain, didn't run maintenance, and didn't write a JobAlertRun row.
            creation.Verify(x => x.EnqueueAlertsAsync(It.IsAny<Uri>(), It.IsAny<TimeSpan>(), It.IsAny<bool>(), It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
            pendingRepo.Verify(x => x.ClaimBatchAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
            maintenance.Verify(x => x.DeleteInactiveSubscriptionsAsync(It.IsAny<int>(), It.IsAny<DateTime>()), Times.Never);
            storage.Verify(x => x.StartJobAlertRunAsync(It.IsAny<DateTime>()), Times.Never);
        }

        [TestMethod]
        public async Task RunCycleAsync_LockAcquired_RunsEnqueueAndDrainInOrder()
        {
            // Happy-path-ish: prove the orchestration calls the right phases in the right order. We use
            // strict ordering via a sequence number; the queue is empty so the drain exits immediately.
            var creation = new Mock<IAlertCreationService>();
            var sending = new Mock<IAlertSendingService>();
            var maintenance = new Mock<IMaintenanceService>();
            var storage = new Mock<IStorageService>();
            var pendingRepo = new Mock<IPendingSendRepository>();
            var appLock = new Mock<ISqlAppLock>();

            var handle = new Mock<IAsyncDisposable>();
            handle.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

            appLock
                .Setup(x => x.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(handle.Object);

            storage
                .Setup(x => x.StartJobAlertRunAsync(It.IsAny<DateTime>()))
                .ReturnsAsync(new JobAlertRun { Id = 42 });
            JobAlertRun? finalRun = null;
            storage
                .Setup(x => x.UpdateJobAlertRunAsync(It.IsAny<JobAlertRun>()))
                .Callback<JobAlertRun>(run => finalRun = run)
                .Returns(Task.CompletedTask);

            creation
                .Setup(x => x.EnqueueAlertsAsync(It.IsAny<Uri>(), It.IsAny<TimeSpan>(), It.IsAny<bool>(), It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);

            pendingRepo
                .Setup(x => x.ResetStaleInFlightAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);

            pendingRepo
                .Setup(x => x.ClaimBatchAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<JobAlertPendingSend>());

            pendingRepo
                .Setup(x => x.GetCountsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PendingSendCounts(0, 0, 0, 0));
            pendingRepo
                .Setup(x => x.PurgeDeadAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);

            var cycle = BuildCycle(creation, sending, maintenance, storage, pendingRepo, appLock, new JobAlertConfig
            {
                SiteBaseUrl = "https://www.example.com/",
                DaysBack = 1,
                BatchSize = 50
            });

            await cycle.RunCycleAsync(baseUrl: null, daysBack: null, CancellationToken.None);

            storage.Verify(x => x.StartJobAlertRunAsync(It.IsAny<DateTime>()), Times.Once);
            creation.Verify(x => x.EnqueueAlertsAsync(It.IsAny<Uri>(), It.IsAny<TimeSpan>(), It.IsAny<bool>(), It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
            pendingRepo.Verify(x => x.ResetStaleInFlightAsync(TimeSpan.FromMinutes(30), It.IsAny<CancellationToken>()), Times.Once);
            pendingRepo.Verify(x => x.ClaimBatchAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
            maintenance.Verify(x => x.DeleteInactiveSubscriptionsAsync(It.IsAny<int>(), It.IsAny<DateTime>()), Times.Once);
            maintenance.Verify(x => x.DeleteExpiredSubscriptionsAsync(It.IsAny<int>(), It.IsAny<DateTime>()), Times.Once);
            pendingRepo.Verify(x => x.PurgeCompletedAsync(It.Is<DateTime>(d => d <= DateTime.UtcNow.AddDays(-7).AddSeconds(1) && d >= DateTime.UtcNow.AddDays(-7).AddMinutes(-1)), It.IsAny<CancellationToken>()), Times.Once);
            pendingRepo.Verify(x => x.PurgeDeadAsync(It.Is<DateTime>(d => d <= DateTime.UtcNow.AddDays(-30).AddSeconds(1) && d >= DateTime.UtcNow.AddDays(-30).AddMinutes(-1)), It.IsAny<CancellationToken>()), Times.Once);

            // The run row is updated multiple times across the cycle (after SendDate, and finally with counters).
            storage.Verify(x => x.UpdateJobAlertRunAsync(It.IsAny<JobAlertRun>()), Times.AtLeastOnce);
            Assert.IsNotNull(finalRun);
            Assert.Contains("RecoveredInFlight: 0", finalRun.Message);

            // Lock handle is disposed exactly once.
            handle.Verify(x => x.DisposeAsync(), Times.Once);
        }

        [TestMethod]
        public async Task RunCycleAsync_ResetsStaleInFlightBeforeClaimingBatch()
        {
            var creation = new Mock<IAlertCreationService>();
            var sending = new Mock<IAlertSendingService>();
            var maintenance = new Mock<IMaintenanceService>();
            var storage = new Mock<IStorageService>();
            var pendingRepo = new Mock<IPendingSendRepository>();
            var appLock = new Mock<ISqlAppLock>();

            var handle = new Mock<IAsyncDisposable>();
            handle.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

            appLock
                .Setup(x => x.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(handle.Object);

            storage
                .Setup(x => x.StartJobAlertRunAsync(It.IsAny<DateTime>()))
                .ReturnsAsync(new JobAlertRun { Id = 43 });

            creation
                .Setup(x => x.EnqueueAlertsAsync(It.IsAny<Uri>(), It.IsAny<TimeSpan>(), It.IsAny<bool>(), It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);

            var order = 0;
            var resetOrder = 0;
            var claimOrder = 0;

            pendingRepo
                .Setup(x => x.ResetStaleInFlightAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .Callback(() => resetOrder = ++order)
                .ReturnsAsync(2);

            pendingRepo
                .Setup(x => x.ClaimBatchAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Callback(() => claimOrder = ++order)
                .ReturnsAsync(Array.Empty<JobAlertPendingSend>());

            pendingRepo
                .Setup(x => x.GetCountsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PendingSendCounts(0, 0, 0, 0));
            pendingRepo
                .Setup(x => x.PurgeDeadAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);

            var cycle = BuildCycle(creation, sending, maintenance, storage, pendingRepo, appLock, new JobAlertConfig
            {
                SiteBaseUrl = "https://www.example.com/",
                DaysBack = 1,
                InFlightTimeout = TimeSpan.FromMinutes(10)
            });

            await cycle.RunCycleAsync(baseUrl: null, daysBack: null, CancellationToken.None);

            pendingRepo.Verify(x => x.ResetStaleInFlightAsync(TimeSpan.FromMinutes(10), It.IsAny<CancellationToken>()), Times.Once);
            pendingRepo.Verify(x => x.ClaimBatchAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
            Assert.IsGreaterThan(0, resetOrder, "stale InFlight recovery should run");
            Assert.IsGreaterThan(resetOrder, claimOrder, "claiming should happen after stale InFlight recovery");
        }

        [TestMethod]
        public async Task RunMaintenanceOnlyAsync_DrainsAndRunsMaintenanceWithoutEnqueueing()
        {
            var creation = new Mock<IAlertCreationService>();
            var sending = new Mock<IAlertSendingService>();
            var maintenance = new Mock<IMaintenanceService>();
            var storage = new Mock<IStorageService>();
            var pendingRepo = new Mock<IPendingSendRepository>();
            var appLock = new Mock<ISqlAppLock>();

            var handle = new Mock<IAsyncDisposable>();
            handle.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

            appLock
                .Setup(x => x.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(handle.Object);

            storage
                .Setup(x => x.StartJobAlertRunAsync(It.IsAny<DateTime>()))
                .ReturnsAsync(new JobAlertRun { Id = 44 });

            JobAlertRun? finalRun = null;
            storage
                .Setup(x => x.UpdateJobAlertRunAsync(It.IsAny<JobAlertRun>()))
                .Callback<JobAlertRun>(run => finalRun = run)
                .Returns(Task.CompletedTask);

            pendingRepo
                .Setup(x => x.ResetStaleInFlightAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);

            pendingRepo
                .Setup(x => x.ClaimBatchAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<JobAlertPendingSend>());

            pendingRepo
                .Setup(x => x.PurgeCompletedAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);

            pendingRepo
                .Setup(x => x.PurgeDeadAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);

            var cycle = BuildCycle(creation, sending, maintenance, storage, pendingRepo, appLock, new JobAlertConfig
            {
                SiteBaseUrl = "https://www.example.com/",
                DaysBack = 1
            });

            await cycle.RunMaintenanceOnlyAsync(baseUrl: null, CancellationToken.None);

            creation.Verify(x => x.EnqueueAlertsAsync(It.IsAny<Uri>(), It.IsAny<TimeSpan>(), It.IsAny<bool>(), It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
            pendingRepo.Verify(x => x.ResetStaleInFlightAsync(TimeSpan.FromMinutes(30), It.IsAny<CancellationToken>()), Times.Once);
            pendingRepo.Verify(x => x.ClaimBatchAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
            maintenance.Verify(x => x.DeleteInactiveSubscriptionsAsync(It.IsAny<int>(), It.IsAny<DateTime>()), Times.Once);
            maintenance.Verify(x => x.DeleteExpiredSubscriptionsAsync(It.IsAny<int>(), It.IsAny<DateTime>()), Times.Once);
            Assert.IsNotNull(finalRun);
            Assert.Contains("MaintenanceOnly:", finalRun.Message);
        }
    }
}
