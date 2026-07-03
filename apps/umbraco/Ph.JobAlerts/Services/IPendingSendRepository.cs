using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Data access for the <c>JobAlertPendingSend</c> durable queue.
    /// </summary>
    public interface IPendingSendRepository
    {
        /// <summary>
        /// Insert a pending send for <paramref name="subscriptionId"/> on <paramref name="bucketDate"/> if one
        /// does not already exist (idempotency by unique index).
        /// </summary>
        /// <returns><c>true</c> if a row was inserted; <c>false</c> if one already existed for this bucket.</returns>
        Task<bool> EnqueueIfAbsentAsync(Guid subscriptionId, DateTime bucketDate, string payloadJson, Guid correlationId, CancellationToken cancellationToken);

        /// <summary>
        /// Atomically claim up to <paramref name="batchSize"/> due rows, flipping them to <c>InFlight</c>
        /// and incrementing <c>AttemptCount</c>.
        /// </summary>
        Task<IReadOnlyList<JobAlertPendingSend>> ClaimBatchAsync(int batchSize, CancellationToken cancellationToken);

        /// <summary>
        /// Returns stale <c>InFlight</c> rows to <c>Pending</c> so they can be retried after a crashed or abandoned worker.
        /// </summary>
        Task<int> ResetStaleInFlightAsync(TimeSpan olderThan, CancellationToken cancellationToken);

        /// <summary>
        /// Record the outcome of a send attempt: marks the row <c>Sent</c>, <c>Dead</c>, or schedules a retry.
        /// </summary>
        /// <returns><c>true</c> if the row was finalized; <c>false</c> if the claim no longer matched.</returns>
        Task<bool> RecordOutcomeAsync(long id, int attemptCount, SendOutcome outcome, DateTime nextAttemptAt, int maxAttempts, CancellationToken cancellationToken);

        /// <summary>
        /// Counts current entries for a run by status. Used to populate per-run observability counters.
        /// </summary>
        Task<PendingSendCounts> GetCountsAsync(Guid correlationId, CancellationToken cancellationToken);

        /// <summary>
        /// Counts rows by status for a specific bucket date. Used by the back-office dashboard to surface
        /// today's queue health to operators.
        /// </summary>
        Task<Models.QueueHealth> GetHealthAsync(DateTime bucketDate, CancellationToken cancellationToken);

        /// <summary>
        /// Purges <c>Sent</c> rows older than <paramref name="olderThan"/>.
        /// </summary>
        Task<int> PurgeCompletedAsync(DateTime olderThan, CancellationToken cancellationToken);

        /// <summary>
        /// Purges <c>Dead</c> rows older than <paramref name="olderThan"/> after the configured triage window.
        /// </summary>
        Task<int> PurgeDeadAsync(DateTime olderThan, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Aggregate counts per run, used for observability.
    /// </summary>
    public sealed record PendingSendCounts(int Enqueued, int Sent, int Retried, int Dead);
}
