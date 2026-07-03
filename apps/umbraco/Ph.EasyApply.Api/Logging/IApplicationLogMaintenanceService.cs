namespace Ph.EasyApply.Api.Logging
{
    /// <summary>
    /// Performs maintenance tasks on application logs, such as aggregation, purging, and analysis.
    /// </summary>
    public interface IApplicationLogMaintenanceService
    {
        Task AggregatePreviousMonthAsync(DateTime? nowUtc = null, CancellationToken ct = default);

        Task AggregateMonthAsync(DateTime periodStartUtc, DateTime periodEndUtc, CancellationToken ct = default);

        Task<int> PurgeWithRetentionAsync(int retentionDays, DateTime? nowUtc = null, CancellationToken ct = default);

        Task<int> PurgeRawOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default);

        Task<string> AnalyzeRecentErrorsAsync(CancellationToken ct = default);
    }
}