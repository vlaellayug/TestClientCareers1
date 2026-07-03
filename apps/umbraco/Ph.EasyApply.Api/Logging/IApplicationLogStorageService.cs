using NPoco;
using Ph.EasyApply.Api.Logging.Models;

namespace Ph.EasyApply.Api.Logging
{
    /// <summary>
    /// Service interface for application log storage. This service is responsible for inserting log entries, searching log entries with filters, deleting old log entries for retention, and providing data for reports and dashboards. 
    /// The implementation of this service can use any storage mechanism (e.g., SQL database, NoSQL database, file storage) as long as it fulfills the contract defined by this interface.
    /// </summary>
    public interface IApplicationLogStorageService
    {
        /// <summary>
        /// Inserts a log entry into the storage. This is used for logging application events, such as job submissions, completions, errors, etc.
        /// </summary>
        /// <param name="entry">The entry to insert</param>
        Task InsertAsync(ApplicationLogEntry entry, CancellationToken ct = default);

        /// <summary>
        /// Searches log entries with optional filters
        /// </summary>
        /// <param name="query">The search query parameters for filtering</param>
        Task<Page<ApplicationLogEntry>> SearchAsync(ApplicationLogSearchQuery query, CancellationToken ct = default);

        /// <summary>
        /// Deletes old attempt rows for retention.
        /// </summary>
        /// <param name="olderThanUtc">The cut off date UTC</param>
        Task<int> DeleteOlderThanAsync(DateTime olderThanUtc, CancellationToken ct = default);

        /// <summary>
        /// Gets the monthly totals for each month
        /// </summary>
        Task<List<ApplicationLogMonthlyTotals>> GetMonthlyTotalsAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets the monthly errors for a given month (only Status='E') with error code and count. This is used for the monthly error report.
        /// </summary>
        /// <param name="year">Optional year number</param>
        /// <param name="month">Optional month number</param>
        Task<List<ApplicationLogMonthlyError>> GetMonthlyErrorsAsync(int year, int month, CancellationToken ct = default);

        /// <summary>
        /// Gets a distinct list of error codes for the given time window. This is used for the monthly error report to determine which error codes to include in the report (only Status='E').
        /// </summary>
        Task<List<string>> GetDistinctErrorCodesAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets a distinct list of language codes for the given time window. This is used for the monthly error report to determine which language codes to include in the report.
        /// </summary>
        Task<List<string>> GetDistinctLanguageCodesAsync(CancellationToken ct = default);

        /// <summary>
        /// Exports the data to CSV
        /// </summary>
        /// <param name="query">The search query to filter out rows by</param>
        Task<List<ApplicationLogEntry>> GetExportDataAsync(ApplicationLogSearchQuery query, CancellationToken ct = default);

        /// <summary>
        /// Gets the dashboard data for the given time window, with optional filters for jobId and jobRef. This is used for the dashboard to show the counts and trends of log entries.
        /// </summary>
        /// <param name="fromUtc">Date from UTC</param>
        /// <param name="toUtc">Date to UTC</param>
        /// <param name="maxRows">Maximum rows to select</param>
        /// <param name="jobId">Optional Job ID</param>
        /// <param name="jobRef">Optional Job Reference</param>
        Task<ApplicationLogDashboardData> GetDashboardDataBatchAsync(DateTime fromUtc, DateTime toUtc, int maxRows = 15, string? jobId = null, string? jobRef = null, CancellationToken ct = default);

        /// <summary>
        /// Adds a "Month-to-Date" (MTD) view to historical table
        /// </summary>
        Task<ApplicationLogMonthlyTotals> GetCurrentMonthTotalsAsync(CancellationToken ct = default);
    }
}