using Microsoft.Extensions.Logging;
using NPoco;
using Ph.Import.Core.Models;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Service to store and retrieve the import log entries in database
    /// </summary>
    public class DatabaseImportLogService : IImportLogService
    {
        private readonly IScopeProvider scopeProvider;
        private readonly ILogger<DatabaseImportLogService> logger;

        public DatabaseImportLogService(IScopeProvider scopeProvider, ILogger<DatabaseImportLogService> logger)
        {
            this.scopeProvider = scopeProvider;
            this.logger = logger;
        }

        /// <summary>
        /// Converts the import response into the format for the log entry
        /// </summary>
        /// <param name="response">The import response</param>
        /// <returns>A log entry</returns>
        public ImportLogEntry ConvertResponse(ImportResponse response)
        {
            return ImportLogEntry.CreateFromResponse(response);
        }

        /// <summary>
        /// Adds a log entry to the database
        /// </summary>
        /// <param name="logEntry">The entry to add</param>
        public async Task LogEntry(ImportLogEntry logEntry)
        {
            using (var scope = scopeProvider.CreateScope())
            {
                await scope.Database.InsertAsync(logEntry);
                scope.Complete();
            }
        }

        /// <summary>
        /// Gets the last entry based on conditions
        /// </summary>
        /// <param name="successful">When true returns the last successful import</param>
        /// <returns>An entry</returns>
        public async Task<ImportLogEntry?> GetLastEntry(bool? successful)
        {
            Sql query;

            if (successful.HasValue)
            {
                query = new Sql($"SELECT TOP 1 * FROM {ImportConfig.ImportLogTableName} WHERE Success = @0 AND DateFinished IS NOT NULL ORDER BY DateFinished DESC;", successful.Value);
            }
            else
            {
                query = new Sql($"SELECT TOP 1 * FROM {ImportConfig.ImportLogTableName} ORDER BY DateFinished DESC;");
            }

            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                return await scope.Database.SingleOrDefaultAsync<ImportLogEntry>(query);
            }
        }

        /// <summary>
        /// Gets a log entry by ID
        /// </summary>
        /// <param name="id">The log ID</param>
        /// <returns>An entry</returns>
        public async Task<ImportLogEntry?> GetById(int id)
        {
            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                return await scope.Database.SingleOrDefaultByIdAsync<ImportLogEntry>(id);
            }
        }

        /// <summary>
        /// Gets the list of all histortical log entries
        /// </summary>
        /// <returns>A list of entries</returns>
        public async Task<List<ImportLogEntryList>> GetLogsList()
        {
            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                return await scope.Database.FetchAsync<ImportLogEntryList>();
            }
        }

        /// <summary>
        /// Gets the log entries grouped by date
        /// </summary>
        /// <returns>A dictionary with the date as key and the log entries as the value</returns>
        public async Task<Dictionary<DateTime, ImportLogEntryList[]>> GetLogsListGroupedByDate()
        {
            var logs = await GetLogsList();

            var grouped = logs.GroupBy(l => l.DateStarted.Date);

            return grouped.ToDictionary(group => group.Key, group => group.OrderByDescending(x => x.DateStarted).ToArray());
        }

        /// <summary>
        /// Returns the <see cref="ImportLogEntry.DateFinished"/> of the most recent successful full-refresh import,
        /// or null if no such row exists yet.
        /// </summary>
        public async Task<DateTime?> GetLastFullRefreshAtAsync()
        {
            var query = new Sql(
                $"SELECT TOP 1 DateFinished FROM {ImportConfig.ImportLogTableName} " +
                "WHERE WasFullRefresh = 1 AND Success = 1 AND DateFinished IS NOT NULL " +
                "ORDER BY DateFinished DESC;");

            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                var value = await scope.Database.ExecuteScalarAsync<DateTime?>(query);
                return value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null;
            }
        }

        /// <summary>
        /// Deletes log entries older then X days
        /// </summary>
        /// <param name="days">The days back</param>
        /// <returns>A count of deleted entries</returns>
        public async Task<int> DeleteLogsOlderThan(int days)
        {
            days = -Math.Abs(days);

            var deleteQuery = new Sql($"DELETE FROM {ImportConfig.ImportLogTableName} WHERE DateStarted < DATEADD(day, {days}, GETDATE());");

            using (var scope = scopeProvider.CreateScope())
            {
                int count = await scope.Database.ExecuteAsync(deleteQuery);
                scope.Complete();

                logger.LogInformation("Deleted {count} rows from the {table} that were over {days} old", count, ImportConfig.ImportLogTableName, days);

                return count;
            }
        }
    }
}
