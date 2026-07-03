namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Orchestrates a single job alert run: create alerts, send them, run maintenance, log a <c>JobAlertRun</c> row.
    /// Shared entry point for both the recurring background job and the manual HTTP trigger.
    /// </summary>
    public interface IJobAlertCycleService
    {
        /// <summary>
        /// Runs the full alert cycle.
        /// </summary>
        /// <param name="baseUrl">The base URL used to generate links in emails. When null the configured site default is used.</param>
        /// <param name="daysBack">Optional override for the lookback window. When null the configured <c>DaysBack</c> is used.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task RunCycleAsync(Uri? baseUrl, int? daysBack, CancellationToken cancellationToken);

        /// <summary>
        /// Runs only queue recovery/draining and retention cleanup. Does not query the search index or enqueue new alerts.
        /// </summary>
        Task RunMaintenanceOnlyAsync(Uri? baseUrl, CancellationToken cancellationToken);
    }
}
