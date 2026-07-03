using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Service for sending out job alerts.
    /// </summary>
    public interface IAlertSendingService
    {
        /// <summary>
        /// Sends a pre-built batch of alerts in-memory (legacy synchronous flow). Prefer <see cref="SendOneAsync"/> for the durable pipeline.
        /// </summary>
        /// <param name="baseUrl">The base URL for the site for links</param>
        /// <param name="alerts">The alerts to send</param>
        Task<SendAlertsResponse> SendAlertsAsync(Uri baseUrl, List<IJobAlert> alerts, CancellationToken cancellationToken = default);

        /// <summary>
        /// Send a single queue item. Returns a classified outcome — the caller is responsible for persisting it back to the queue.
        /// </summary>
        /// <param name="baseUrl">The base URL for the site for links.</param>
        /// <param name="item">The pending send row that was claimed by the drainer.</param>
        /// <param name="alert">The deserialized payload (a <see cref="JobAlert"/>).</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<SendOutcome> SendOneAsync(Uri baseUrl, JobAlertPendingSend item, IJobAlert alert, CancellationToken cancellationToken = default);
    }
}
