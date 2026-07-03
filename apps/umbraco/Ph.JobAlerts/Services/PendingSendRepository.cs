using Microsoft.Extensions.Logging;
using Ph.JobAlerts.Models;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// NPoco-backed implementation of <see cref="IPendingSendRepository"/>.
    /// </summary>
    /// <remarks>
    /// All operations open their own NPoco scope so the repository is safe to use from a
    /// <c>Parallel.ForEachAsync</c> body — scopes are not thread-safe but each call gets a fresh one.
    /// The unique index <c>(SubscriptionId, BucketDate)</c> on <c>JobAlertPendingSend</c> is what guarantees
    /// idempotency on enqueue; the <c>UPDATE … OUTPUT inserted.*</c> pattern is what guarantees no two
    /// parallel drainers claim the same row.
    /// </remarks>
    public sealed class PendingSendRepository : IPendingSendRepository
    {
        private const string Table = JobAlertConfig.JobAlertPendingSendTableName;

        private readonly IScopeProvider scopeProvider;
        private readonly ILogger<PendingSendRepository> logger;

        public PendingSendRepository(IScopeProvider scopeProvider, ILogger<PendingSendRepository> logger)
        {
            this.scopeProvider = scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<bool> EnqueueIfAbsentAsync(Guid subscriptionId, DateTime bucketDate, string payloadJson, Guid correlationId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope();

            // INSERT-WHERE-NOT-EXISTS so duplicate enqueues silently no-op without needing exception handling.
            // The unique index is the ultimate guard if two enqueuers race (one will violate, the second insert below sees zero affected rows).
            var sql = $@"
INSERT INTO [{Table}] (SubscriptionId, BucketDate, Status, AttemptCount, NextAttemptAt, PayloadJson, CorrelationId, CreatedAt, UpdatedAt)
SELECT @0, @1, @2, 0, @3, @4, @5, @3, @3
WHERE NOT EXISTS (SELECT 1 FROM [{Table}] WHERE SubscriptionId = @0 AND BucketDate = @1);";

            var now = DateTime.UtcNow;
            int affected;
            try
            {
                affected = await scope.Database.ExecuteAsync(sql, subscriptionId, bucketDate.Date, (byte)JobAlertPendingSendStatus.Pending, now, payloadJson, correlationId);
            }
            catch (Exception ex) when (IsUniqueViolation(ex))
            {
                // Race: another enqueuer beat us to the same (SubscriptionId, BucketDate). That's the intended idempotent outcome.
                logger.LogDebug("PendingSendRepository: duplicate enqueue ignored for {SubscriptionId}/{BucketDate}.", subscriptionId, bucketDate.Date);
                scope.Complete();
                return false;
            }

            scope.Complete();
            return affected > 0;
        }

        public async Task<int> ResetStaleInFlightAsync(TimeSpan olderThan, CancellationToken cancellationToken)
        {
            if (olderThan <= TimeSpan.Zero)
            {
                olderThan = TimeSpan.FromMinutes(30);
            }

            cancellationToken.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope();

            var now = DateTime.UtcNow;
            var cutoff = now - olderThan;
            var sql = $@"
UPDATE [{Table}]
   SET Status = @0,
       NextAttemptAt = @1,
       LastError = @2,
       UpdatedAt = @1
 WHERE Status = @3
   AND UpdatedAt < @4;";

            var reset = await scope.Database.ExecuteAsync(
                sql,
                (byte)JobAlertPendingSendStatus.Pending,
                now,
                "Reset stale InFlight claim",
                (byte)JobAlertPendingSendStatus.InFlight,
                cutoff);

            scope.Complete();

            if (reset > 0)
            {
                logger.LogWarning("PendingSendRepository: reset {Count} stale InFlight pending sends older than {Cutoff:O}.", reset, cutoff);
            }

            return reset;
        }

        public async Task<IReadOnlyList<JobAlertPendingSend>> ClaimBatchAsync(int batchSize, CancellationToken cancellationToken)
        {
            if (batchSize <= 0)
            {
                return [];
            }

            cancellationToken.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope();
            var now = DateTime.UtcNow;

            // Three-step claim inside a single Umbraco scope (so all three see and commit a consistent state):
            //
            //   1. SELECT the Ids to claim under UPDLOCK so other drainers skip them (READPAST) and we can't
            //      lose them to a concurrent change before step 2 runs.
            //   2. UPDATE those exact Ids to InFlight, also asserting Status=Pending in the WHERE clause as a
            //      belt-and-braces guard against drift.
            //   3. SELECT the now-claimed rows so we can hand them to the workers.
            //
            // An earlier UPDATE … OUTPUT inserted.* single-statement form turned out to interact badly with
            // NPoco's FetchAsync — the OUTPUT result set sometimes ran but the row state didn't persist as a
            // single committed change. Splitting it into three explicit statements makes the lifecycle obvious
            // and removes the magic.

            var pickIdsSql = $@"
SELECT TOP (@0) Id
  FROM [{Table}] WITH (UPDLOCK, ROWLOCK, READPAST)
 WHERE Status = @1 AND NextAttemptAt <= @2
 ORDER BY NextAttemptAt;";

            var ids = await scope.Database.FetchAsync<long>(
                pickIdsSql,
                batchSize,
                (byte)JobAlertPendingSendStatus.Pending,
                now);

            if (ids.Count == 0)
            {
                scope.Complete();
                return [];
            }

            // NPoco doesn't natively expand IEnumerable parameters into an IN clause when using string SQL,
            // so build the IN list inline. The values are bigints we just read from the DB — no injection risk.
            var idList = string.Join(",", ids);

            var updateSql = $@"
UPDATE [{Table}]
   SET Status = @0,
       AttemptCount = AttemptCount + 1,
       UpdatedAt = @1
 WHERE Status = @2
   AND Id IN ({idList});";

            await scope.Database.ExecuteAsync(
                updateSql,
                (byte)JobAlertPendingSendStatus.InFlight,
                now,
                (byte)JobAlertPendingSendStatus.Pending);

            var fetchSql = $@"
SELECT *
  FROM [{Table}]
 WHERE Status = @0
   AND Id IN ({idList});";

            var rows = await scope.Database.FetchAsync<JobAlertPendingSend>(
                fetchSql,
                (byte)JobAlertPendingSendStatus.InFlight);

            scope.Complete();
            return rows;
        }

        public async Task<bool> RecordOutcomeAsync(long id, int attemptCount, SendOutcome outcome, DateTime nextAttemptAt, int maxAttempts, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            byte newStatus = outcome.Kind switch
            {
                SendOutcomeKind.Success => (byte)JobAlertPendingSendStatus.Sent,
                SendOutcomeKind.PermanentFailure => (byte)JobAlertPendingSendStatus.Dead,
                SendOutcomeKind.TransientFailure when attemptCount >= maxAttempts => (byte)JobAlertPendingSendStatus.Dead,
                _ => (byte)JobAlertPendingSendStatus.Pending
            };

            using var scope = scopeProvider.CreateScope();

            var sql = $@"
UPDATE [{Table}]
   SET Status = @1,
       NextAttemptAt = @2,
       LastError = @3,
       UpdatedAt = @4
 WHERE Id = @0
   AND Status = @5
   AND AttemptCount = @6;";

            var lastError = outcome.Kind == SendOutcomeKind.Success ? null : Truncate(outcome.Reason, 512);

            var affected = await scope.Database.ExecuteAsync(sql, id, newStatus, nextAttemptAt, lastError, DateTime.UtcNow, (byte)JobAlertPendingSendStatus.InFlight, attemptCount);
            scope.Complete();
            return affected > 0;
        }

        public async Task<PendingSendCounts> GetCountsAsync(Guid correlationId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope(autoComplete: true);

            // One aggregate row across all statuses in this run.
            var sql = $@"
SELECT
    COUNT(*)                                              AS Enqueued,
    SUM(CASE WHEN Status = @1 THEN 1 ELSE 0 END)          AS Sent,
    SUM(CASE WHEN AttemptCount > 1 THEN 1 ELSE 0 END)     AS Retried,
    SUM(CASE WHEN Status = @2 THEN 1 ELSE 0 END)          AS Dead
  FROM [{Table}]
 WHERE CorrelationId = @0;";

            var row = await scope.Database.FirstOrDefaultAsync<CountsRow>(
                sql,
                correlationId,
                (byte)JobAlertPendingSendStatus.Sent,
                (byte)JobAlertPendingSendStatus.Dead);

            return row is null
                ? new PendingSendCounts(0, 0, 0, 0)
                : new PendingSendCounts(row.Enqueued, row.Sent, row.Retried, row.Dead);
        }

        public async Task<Models.QueueHealth> GetHealthAsync(DateTime bucketDate, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope(autoComplete: true);

            // One aggregate row per status for the given bucket date. Counts pivot around the status enum
            // so the dashboard can render a single horizontal summary.
            var sql = $@"
SELECT
    SUM(CASE WHEN Status = @1 THEN 1 ELSE 0 END)  AS Pending,
    SUM(CASE WHEN Status = @2 THEN 1 ELSE 0 END)  AS InFlight,
    SUM(CASE WHEN Status = @3 THEN 1 ELSE 0 END)  AS Sent,
    SUM(CASE WHEN Status = @4 THEN 1 ELSE 0 END)  AS Failed,
    SUM(CASE WHEN Status = @5 THEN 1 ELSE 0 END)  AS Dead,
    COUNT(*)                                       AS Total
  FROM [{Table}]
 WHERE BucketDate = @0;";

            var row = await scope.Database.FirstOrDefaultAsync<HealthRow>(
                sql,
                bucketDate.Date,
                (byte)JobAlertPendingSendStatus.Pending,
                (byte)JobAlertPendingSendStatus.InFlight,
                (byte)JobAlertPendingSendStatus.Sent,
                (byte)JobAlertPendingSendStatus.Failed,
                (byte)JobAlertPendingSendStatus.Dead);

            return new Models.QueueHealth
            {
                BucketDate = bucketDate.Date,
                Pending = row?.Pending ?? 0,
                InFlight = row?.InFlight ?? 0,
                Sent = row?.Sent ?? 0,
                Failed = row?.Failed ?? 0,
                Dead = row?.Dead ?? 0,
                Total = row?.Total ?? 0,
            };
        }

        public async Task<int> PurgeCompletedAsync(DateTime olderThan, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope();

            var sql = $@"DELETE FROM [{Table}] WHERE Status = @0 AND UpdatedAt < @1;";

            var deleted = await scope.Database.ExecuteAsync(sql, (byte)JobAlertPendingSendStatus.Sent, olderThan);

            scope.Complete();
            return deleted;
        }

        public async Task<int> PurgeDeadAsync(DateTime olderThan, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope();

            var sql = $@"DELETE FROM [{Table}] WHERE Status = @0 AND UpdatedAt < @1;";

            var deleted = await scope.Database.ExecuteAsync(sql, (byte)JobAlertPendingSendStatus.Dead, olderThan);

            scope.Complete();
            return deleted;
        }

        private static bool IsUniqueViolation(Exception ex)
        {
            // SQL Server: 2601 (unique index) or 2627 (unique constraint).
            for (var current = ex; current is not null; current = current.InnerException)
            {
                var msg = current.Message ?? string.Empty;
                if (msg.Contains("2601") || msg.Contains("2627") || msg.Contains("duplicate key", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static string? Truncate(string? value, int max)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Length <= max ? value : value[..max];
        }

        private sealed class CountsRow
        {
            public int Enqueued { get; set; }
            public int Sent { get; set; }
            public int Retried { get; set; }
            public int Dead { get; set; }
        }

        private sealed class HealthRow
        {
            public int Pending { get; set; }
            public int InFlight { get; set; }
            public int Sent { get; set; }
            public int Failed { get; set; }
            public int Dead { get; set; }
            public int Total { get; set; }
        }
    }
}
