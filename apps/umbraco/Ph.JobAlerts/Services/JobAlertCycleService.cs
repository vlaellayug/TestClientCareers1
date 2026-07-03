using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.JobAlerts.Models;
using Serilog.Context;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Orchestrates a single job alert run. Shared entry point for both the recurring background job and the manual HTTP trigger.
    /// </summary>
    public sealed class JobAlertCycleService : IJobAlertCycleService
    {
        internal const string CycleLockResource = "Ph.JobAlerts.Cycle";

        private readonly IAlertCreationService creationService;
        private readonly IAlertSendingService sendingService;
        private readonly IMaintenanceService maintenanceService;
        private readonly IStorageService storageService;
        private readonly IPendingSendRepository pendingRepo;
        private readonly ISqlAppLock appLock;
        private readonly IBaseUrlResolver baseUrlResolver;
        private readonly IOptions<JobAlertConfig> config;
        private readonly ILogger<JobAlertCycleService> logger;

        public JobAlertCycleService(IAlertCreationService creationService, IAlertSendingService sendingService, IMaintenanceService maintenanceService, IStorageService storageService,
            IPendingSendRepository pendingRepo, ISqlAppLock appLock, IBaseUrlResolver baseUrlResolver, IOptions<JobAlertConfig> config, ILogger<JobAlertCycleService> logger)
        {
            this.creationService = creationService ?? throw new ArgumentNullException(nameof(creationService));
            this.sendingService = sendingService ?? throw new ArgumentNullException(nameof(sendingService));
            this.maintenanceService = maintenanceService ?? throw new ArgumentNullException(nameof(maintenanceService));
            this.storageService = storageService ?? throw new ArgumentNullException(nameof(storageService));
            this.pendingRepo = pendingRepo ?? throw new ArgumentNullException(nameof(pendingRepo));
            this.appLock = appLock ?? throw new ArgumentNullException(nameof(appLock));
            this.baseUrlResolver = baseUrlResolver ?? throw new ArgumentNullException(nameof(baseUrlResolver));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task RunCycleAsync(Uri? baseUrl, int? daysBack, CancellationToken cancellationToken)
        {
            var effectiveBaseUrl = baseUrl ?? baseUrlResolver.Resolve();
            if (effectiveBaseUrl is null)
            {
                logger.LogError("Job Alerts: No base URL available — set Umbraco:CMS:WebRouting:UmbracoApplicationUrl, PhCreative:JobAlerts:SiteBaseUrl, configure an Umbraco domain on the home page, or call via the HTTP trigger. Aborting cycle.");
                return;
            }

            var effectiveDaysBack = daysBack ?? config.Value.DaysBack;
            if (effectiveDaysBack < 1)
            {
                logger.LogError("Job Alerts: daysBack must be at least 1 (got {DaysBack}). Aborting cycle.", effectiveDaysBack);
                return;
            }

            // Stage 7: correlation id for the whole run, surfaced into every downstream log via Serilog LogContext.
            var correlationId = Guid.NewGuid();
            using var _ = LogContext.PushProperty("JobAlertRunId", correlationId);

            // Stage 3: prevent concurrent runs across web instances.
            await using var handle = await appLock.TryAcquireAsync(
                CycleLockResource,
                TimeSpan.FromSeconds(config.Value.LockTimeoutSeconds),
                cancellationToken);

            if (handle is null)
            {
                logger.LogInformation("Job Alerts: Cycle skipped — another instance is already running.");
                return;
            }

            logger.LogInformation("Job Alerts: Starting run {CorrelationId} at {url} looking {days} days back.", correlationId, effectiveBaseUrl, effectiveDaysBack);

            var run = await storageService.StartJobAlertRunAsync(DateTime.UtcNow);

            try
            {
                // Phase 1 — enqueue. Idempotent on (SubscriptionId, BucketDate); safe to re-run within the same day.
                var bucketDate = DateTime.UtcNow.Date;
                var enqueued = await creationService.EnqueueAlertsAsync(effectiveBaseUrl, TimeSpan.FromDays(effectiveDaysBack), config.Value.IncludeCulture, correlationId, bucketDate, cancellationToken);

                logger.LogInformation("Job Alerts: Enqueued {Enqueued} pending sends for run {CorrelationId}.", enqueued, correlationId);

                run.SendDate = DateTime.UtcNow;
                await storageService.UpdateJobAlertRunAsync(run);

                cancellationToken.ThrowIfCancellationRequested();

                // Phase 2 — drain until the queue empties for this run (or we hit cancellation).
                var drainStats = await DrainAsync(effectiveBaseUrl, correlationId, cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                var maintenanceStats = await RunMaintenanceTasksAsync(cancellationToken);

                // Stage 7 — populate counters on the run row.
                var counts = await pendingRepo.GetCountsAsync(correlationId, cancellationToken);

                run.Completed = true;
                run.FinishDate = DateTime.UtcNow;
                run.EmailsSent = drainStats.Sent;
                run.FailedCount = drainStats.Failed;
                run.Deleted = maintenanceStats.InactiveRemoved + maintenanceStats.ExpiredDeleted;
                run.Message = $"Enqueued: {counts.Enqueued}, Sent: {counts.Sent}, Retried: {counts.Retried}, Dead: {counts.Dead}, RecoveredInFlight: {drainStats.RecoveredInFlight}, Purged: {maintenanceStats.Purged}, DeadPurged: {maintenanceStats.DeadPurged}, InactiveDeleted: {maintenanceStats.InactiveRemoved}, ExpiredDeleted: {maintenanceStats.ExpiredDeleted}";

                await storageService.UpdateJobAlertRunAsync(run);

                logger.LogInformation("Job Alerts: Run {CorrelationId} complete — {Message}", correlationId, run.Message);
            }
            catch (OperationCanceledException)
            {
                run.Completed = false;
                run.FinishDate = DateTime.UtcNow;

                try { await storageService.UpdateJobAlertRunAsync(run); }
                catch { /* swallow in cancel path */ }

                logger.LogInformation("Job Alerts: Run {CorrelationId} cancelled at {time}", correlationId, run.FinishDate);
                throw;
            }
            catch (Exception ex)
            {
                run.Completed = false;
                run.FinishDate = DateTime.UtcNow;
                run.Message = $"Run failed: {ex.Message}";

                try { await storageService.UpdateJobAlertRunAsync(run); }
                catch { /* best-effort */ }

                logger.LogError(ex, "Job Alerts: Run {CorrelationId} failed.", correlationId);
                throw;
            }
        }

        public async Task RunMaintenanceOnlyAsync(Uri? baseUrl, CancellationToken cancellationToken)
        {
            var effectiveBaseUrl = baseUrl ?? baseUrlResolver.Resolve();
            if (effectiveBaseUrl is null)
            {
                logger.LogError("Job Alerts: No base URL available for maintenance-only queue drain. Aborting scheduler tick.");
                return;
            }

            var correlationId = Guid.NewGuid();
            using var _ = LogContext.PushProperty("JobAlertRunId", correlationId);

            await using var handle = await appLock.TryAcquireAsync(
                CycleLockResource,
                TimeSpan.FromSeconds(config.Value.LockTimeoutSeconds),
                cancellationToken);

            if (handle is null)
            {
                logger.LogInformation("Job Alerts: Maintenance-only cycle skipped — another instance is already running.");
                return;
            }

            logger.LogInformation("Job Alerts: Starting maintenance-only run {CorrelationId} at {url}.", correlationId, effectiveBaseUrl);

            var run = await storageService.StartJobAlertRunAsync(DateTime.UtcNow);

            try
            {
                run.SendDate = DateTime.UtcNow;
                await storageService.UpdateJobAlertRunAsync(run);

                var drainStats = await DrainAsync(effectiveBaseUrl, correlationId, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();

                var maintenanceStats = await RunMaintenanceTasksAsync(cancellationToken);

                run.Completed = true;
                run.FinishDate = DateTime.UtcNow;
                run.EmailsSent = drainStats.Sent;
                run.FailedCount = drainStats.Failed;
                run.Deleted = maintenanceStats.InactiveRemoved + maintenanceStats.ExpiredDeleted;
                run.Message = $"MaintenanceOnly: Sent: {drainStats.Sent}, Failed: {drainStats.Failed}, RecoveredInFlight: {drainStats.RecoveredInFlight}, Purged: {maintenanceStats.Purged}, DeadPurged: {maintenanceStats.DeadPurged}, InactiveDeleted: {maintenanceStats.InactiveRemoved}, ExpiredDeleted: {maintenanceStats.ExpiredDeleted}";

                await storageService.UpdateJobAlertRunAsync(run);

                logger.LogInformation("Job Alerts: Maintenance-only run {CorrelationId} complete — {Message}", correlationId, run.Message);
            }
            catch (OperationCanceledException)
            {
                run.Completed = false;
                run.FinishDate = DateTime.UtcNow;

                try { await storageService.UpdateJobAlertRunAsync(run); }
                catch { /* swallow in cancel path */ }

                logger.LogInformation("Job Alerts: Maintenance-only run {CorrelationId} cancelled at {time}", correlationId, run.FinishDate);
                throw;
            }
            catch (Exception ex)
            {
                run.Completed = false;
                run.FinishDate = DateTime.UtcNow;
                run.Message = $"Maintenance-only run failed: {ex.Message}";

                try { await storageService.UpdateJobAlertRunAsync(run); }
                catch { /* best-effort */ }

                logger.LogError(ex, "Job Alerts: Maintenance-only run {CorrelationId} failed.", correlationId);
                throw;
            }
        }

        private async Task<MaintenanceStats> RunMaintenanceTasksAsync(CancellationToken cancellationToken)
        {
            var from = DateTime.UtcNow;
            var inactiveRemoved = await maintenanceService.DeleteInactiveSubscriptionsAsync(config.Value.DeleteInactiveAfterDays, from);
            var expiredDeleted = await maintenanceService.DeleteExpiredSubscriptionsAsync(config.Value.ExpiryMonths, from);
            var purgeCutoff = DateTime.UtcNow - TimeSpan.FromDays(config.Value.SentRetentionDays);
            var purged = await pendingRepo.PurgeCompletedAsync(purgeCutoff, cancellationToken);
            var deadPurgeCutoff = DateTime.UtcNow - TimeSpan.FromDays(config.Value.DeadRetentionDays);
            var deadPurged = await pendingRepo.PurgeDeadAsync(deadPurgeCutoff, cancellationToken);

            return new MaintenanceStats(inactiveRemoved, expiredDeleted, purged, deadPurged);
        }

        /// <summary>
        /// Drains the pending-send queue in batches, with bounded parallelism per batch.
        /// </summary>
        /// <remarks>
        /// We deliberately spawn each worker via <c>Task.Run</c> inside <see cref="ExecutionContext.SuppressFlow"/>
        /// rather than using <c>Parallel.ForEachAsync</c>. Reason: NPoco's <c>IScope</c> and Umbraco's scope
        /// provider both stash their "ambient scope" in <c>AsyncLocal</c>. When ExecutionContext flows into
        /// parallel iterations, every worker inherits the cycle's ambient scope and tries to share its
        /// <c>DbConnection</c> — which trips "There is already an open DataReader" and "Scope being disposed
        /// is not the Ambient Scope" errors. Suppressing flow at task-creation gives each worker a clean
        /// context; the Serilog correlation id is re-pushed explicitly so logs still group by run.
        /// </remarks>
        private async Task<DrainStats> DrainAsync(Uri baseUrl, Guid correlationId, CancellationToken cancellationToken)
        {
            var sent = 0;
            var failed = 0;
            var recovered = 0;
            var processedOutcomes = new Dictionary<long, SendOutcome>();

            var maxParallel = Math.Max(1, config.Value.MaxDegreeOfParallelism);
            using var concurrencyLimiter = new SemaphoreSlim(maxParallel, maxParallel);

            while (!cancellationToken.IsCancellationRequested)
            {
                var recoveredThisBatch = await pendingRepo.ResetStaleInFlightAsync(config.Value.InFlightTimeout, cancellationToken);
                if (recoveredThisBatch > 0)
                {
                    recovered += recoveredThisBatch;
                    logger.LogWarning("Job Alerts: Recovered {Count} stale InFlight pending sends before claiming the next batch.", recoveredThisBatch);
                }

                var batch = await pendingRepo.ClaimBatchAsync(config.Value.BatchSize, cancellationToken);
                if (batch.Count == 0)
                {
                    break;
                }

                logger.LogInformation("Job Alerts: Drain claimed batch of {Count}.", batch.Count);

                var workBatch = new List<JobAlertPendingSend>(batch.Count);
                foreach (var item in batch)
                {
                    if (processedOutcomes.TryGetValue(item.Id, out var previousOutcome))
                    {
                        logger.LogWarning(
                            "Job Alerts: pending send {PendingId} was claimed more than once in run {CorrelationId}; restoring previous outcome {Outcome} without sending again.",
                            item.Id,
                            correlationId,
                            previousOutcome.Kind);

                        var nextAttemptAt = ComputeNextAttempt(item.AttemptCount, previousOutcome);
                        await pendingRepo.RecordOutcomeAsync(item.Id, item.AttemptCount, previousOutcome, nextAttemptAt, config.Value.MaxAttempts, cancellationToken);
                    }
                    else
                    {
                        workBatch.Add(item);
                    }
                }

                if (workBatch.Count == 0)
                {
                    break;
                }

                var workers = new List<Task>(workBatch.Count);

                foreach (var item in workBatch)
                {
                    // Block here (asynchronously) if we're at the parallelism cap — this is what gives us
                    // bounded concurrency without inheriting the parent ambient scope into each worker.
                    await concurrencyLimiter.WaitAsync(cancellationToken);

                    Task worker;
                    var capturedItem = item;

                    // SuppressFlow around the Task.Run call — the new task starts with a fresh ExecutionContext
                    // (no inherited NPoco/Umbraco ambient scope). The using is for just the Task.Run call site;
                    // the rest of the foreach body runs in the original context.
                    using (ExecutionContext.SuppressFlow())
                    {
                        worker = Task.Run(async () =>
                        {
                            // Re-push the correlation id into LogContext so structured logs from this worker
                            // still carry JobAlertRunId={correlationId}. LogContext is its own AsyncLocal so
                            // suppressing flow above drops the parent's properties; we put ours back.
                            using (LogContext.PushProperty("JobAlertRunId", correlationId))
                            {
                                try
                                {
                                    var outcome = await ProcessOneAsync(baseUrl, capturedItem, cancellationToken,
                                        onSuccess: () => Interlocked.Increment(ref sent),
                                        onFailure: () => Interlocked.Increment(ref failed));

                                    lock (processedOutcomes)
                                    {
                                        processedOutcomes[capturedItem.Id] = outcome;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    // Anything that escapes ProcessOneAsync is treated as a worker-level failure;
                                    // log so it doesn't get lost, but don't crash the whole drain.
                                    logger.LogError(ex, "Job Alerts: Worker crashed processing pending send {PendingId}.", capturedItem.Id);
                                    Interlocked.Increment(ref failed);
                                }
                                finally
                                {
                                    concurrencyLimiter.Release();
                                }
                            }
                        }, cancellationToken);
                    }

                    workers.Add(worker);
                }

                await Task.WhenAll(workers);
            }

            return new DrainStats(sent, failed, recovered);
        }

        private async Task<SendOutcome> ProcessOneAsync(Uri baseUrl, JobAlertPendingSend item, CancellationToken ct, Action onSuccess, Action onFailure)
        {
            var outcome = await SendOneRowAsync(baseUrl, item, ct);

            if (outcome.Kind == SendOutcomeKind.Success)
            {
                onSuccess();
            }
            else
            {
                onFailure();
            }

            var nextAttemptAt = ComputeNextAttempt(item.AttemptCount, outcome);
            var finalized = await pendingRepo.RecordOutcomeAsync(item.Id, item.AttemptCount, outcome, nextAttemptAt, config.Value.MaxAttempts, ct);
            if (!finalized)
            {
                logger.LogWarning(
                    "Job Alerts: outcome {Outcome} for pending send {PendingId} was not recorded because the row no longer matched the claim. Subscription stats were not updated.",
                    outcome.Kind,
                    item.Id);

                return outcome;
            }

            // Subscription-level stats use the atomic UPDATE that survives parallel callers.
            // We update FailedCount on the subscription only on terminal outcomes (Sent or Dead),
            // not on every transient retry — otherwise FailedCount inflates and we'd deactivate
            // healthy subscriptions during a temporary SMTP outage.
            var terminal = outcome.Kind == SendOutcomeKind.Success
                || outcome.Kind == SendOutcomeKind.PermanentFailure
                || (outcome.Kind == SendOutcomeKind.TransientFailure && item.AttemptCount >= config.Value.MaxAttempts);

            if (terminal)
            {
                await storageService.RecordSendOutcomeAsync(
                    item.SubscriptionId,
                    outcome.Kind == SendOutcomeKind.Success,
                    config.Value.MaxFailuresBeforeDisabling,
                    DateTime.UtcNow);
            }

            logger.LogInformation("Job Alerts: send outcome {Outcome} for {SubscriptionId} attempt {AttemptCount}{ReasonSuffix}",
                outcome.Kind, item.SubscriptionId, item.AttemptCount,
                outcome.Reason is null ? string.Empty : $" — {outcome.Reason}");

            return outcome;
        }

        private async Task<SendOutcome> SendOneRowAsync(Uri baseUrl, JobAlertPendingSend item, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(item.PayloadJson))
            {
                return SendOutcome.Permanent("Empty payload");
            }

            JobAlert? alert;
            try
            {
                alert = JsonSerializer.Deserialize<JobAlert>(item.PayloadJson, AlertCreationService.PayloadJsonOptions);
            }
            catch (JsonException ex)
            {
                return SendOutcome.Permanent($"Payload could not be deserialized: {ex.Message}");
            }

            if (alert is null)
            {
                return SendOutcome.Permanent("Payload deserialized to null");
            }

            try
            {
                return await sendingService.SendOneAsync(baseUrl, item, alert, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // SendOneAsync already classifies most failures internally, but anything that escapes it (e.g. an unexpected
                // exception from the email builder) lands here and is classified the same way.
                return FailureClassifier.Classify(ex);
            }
        }

        internal DateTime ComputeNextAttempt(int attemptCount, SendOutcome outcome)
        {
            if (outcome.Kind == SendOutcomeKind.Success || outcome.Kind == SendOutcomeKind.PermanentFailure)
            {
                // Won't be retried; the value is informational at this point but we set it to now to be tidy.
                return DateTime.UtcNow;
            }

            var baseBackoff = config.Value.BaseBackoff;
            if (baseBackoff <= TimeSpan.Zero)
            {
                baseBackoff = TimeSpan.FromMinutes(2);
            }

            // attemptCount has already been incremented by the claim, so exponent uses (attemptCount - 1).
            var exponent = Math.Max(0, attemptCount - 1);
            // Cap the exponent so a misconfigured BaseBackoff doesn't overflow.
            var safeExponent = Math.Min(exponent, 12);
            var now = DateTime.UtcNow;
            var multiplier = 1L << safeExponent;
            var maxBackoffTicks = DateTime.MaxValue.Ticks - now.Ticks - TimeSpan.FromSeconds(30).Ticks;
            if (maxBackoffTicks < 0)
            {
                maxBackoffTicks = 0;
            }
            var backoffTicks = baseBackoff.Ticks > maxBackoffTicks / multiplier
                ? maxBackoffTicks
                : baseBackoff.Ticks * multiplier;
            var backoff = TimeSpan.FromTicks(backoffTicks);

            // Jitter 0-30 seconds so a thundering herd of retries doesn't realign.
            var jitterSeconds = Random.Shared.NextDouble() * 30.0;
            return now + backoff + TimeSpan.FromSeconds(jitterSeconds);
        }

        private readonly record struct DrainStats(int Sent, int Failed, int RecoveredInFlight);

        private readonly record struct MaintenanceStats(int InactiveRemoved, int ExpiredDeleted, int Purged, int DeadPurged);
    }
}
