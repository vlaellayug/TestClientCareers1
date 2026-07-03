using Ph.Import.Core.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Represents a service for retrieving and persisting import log entries
    /// </summary>
    public interface IImportLogService
    {
        ImportLogEntry ConvertResponse(ImportResponse response);

        Task<int> DeleteLogsOlderThan(int days);

        Task<ImportLogEntry?> GetById(int id);

        Task<ImportLogEntry?> GetLastEntry(bool? successful);

        Task<List<ImportLogEntryList>> GetLogsList();

        Task<Dictionary<DateTime, ImportLogEntryList[]>> GetLogsListGroupedByDate();

        Task LogEntry(ImportLogEntry logEntry);

        /// <summary>
        /// Gets the <see cref="ImportLogEntry.DateFinished"/> of the most recent successful import that ran with
        /// <see cref="ImportLogEntry.WasFullRefresh"/> set. Used by the summary-skip pipeline to decide whether
        /// the periodic full-refresh window has elapsed.
        /// </summary>
        /// <returns>The timestamp of the last successful full-refresh import, or null if no such row exists.</returns>
        Task<DateTime?> GetLastFullRefreshAtAsync();
    }
}