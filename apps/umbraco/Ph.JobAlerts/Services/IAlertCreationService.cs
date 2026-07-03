using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Service for populating (but not sending) job alerts.
    /// </summary>
    public interface IAlertCreationService
    {
        /// <summary>
        /// Creates a list of job alerts in memory (legacy synchronous flow). Prefer <see cref="EnqueueAlertsAsync"/> for the durable pipeline.
        /// </summary>
        /// <param name="baseUrl">The base URL of the site. This is used to generate absolute links.</param>
        /// <param name="timePeriod">The time period used to consider whether an alert is new or not</param>
        /// <param name="includeCulture">Whether to include the alert culture in process (true if jobs variant otherwise false)</param>
        /// <returns>A list of alerts</returns>
        Task<List<IJobAlert>> CreateAlertsAsync(Uri baseUrl, TimeSpan timePeriod, bool includeCulture, CancellationToken cancellationToken = default);

        /// <summary>
        /// Enumerates active subscriptions, finds matching new jobs, and persists one row per match to the
        /// <c>JobAlertPendingSend</c> queue. Idempotent on <c>(SubscriptionId, BucketDate)</c>.
        /// </summary>
        /// <param name="baseUrl">The base URL of the site.</param>
        /// <param name="timePeriod">The lookback window for "new" jobs.</param>
        /// <param name="includeCulture">Whether to include the subscription culture in the search.</param>
        /// <param name="correlationId">The current run's correlation id (stored on each enqueued row).</param>
        /// <param name="bucketDate">The logical day this run "covers"; forms half of the idempotency key.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The number of new rows inserted (excluding silent no-ops for already-enqueued buckets).</returns>
        Task<int> EnqueueAlertsAsync(Uri baseUrl, TimeSpan timePeriod, bool includeCulture, Guid correlationId, DateTime bucketDate, CancellationToken cancellationToken = default);
    }
}
