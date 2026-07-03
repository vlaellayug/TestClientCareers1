using Microsoft.Extensions.Logging;
using NPoco;
using Ph.OpenAI.Models;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.OpenAI.Services
{
    /// <summary>
    /// Service for logging token usage for OpenAI services
    /// </summary>
    public sealed class DatabaseTokenLogService : ITokenLogService
    {
        private readonly IScopeProvider scopeProvider;
        private readonly ILogger<DatabaseTokenLogService> logger;
        private int _deleteRun = 0;

        public DatabaseTokenLogService(IScopeProvider scopeProvider, ILogger<DatabaseTokenLogService> logger)
        {
            this.scopeProvider = scopeProvider;
            this.logger = logger;
        }

        /// <summary>
        /// Logs the token usage for a completion response
        /// </summary>
        /// <param name="completion">The completion response</param>
        /// <param name="userId">The Umbraco user ID making request</param>
        public async Task LogCompletionAsync(TokenLogEntry logEntry)
        {
            using (var scope = scopeProvider.CreateScope())
            {
                await scope.Database.InsertAsync(logEntry);
                scope.Complete();
            }
        }

        /// <summary>
        /// Gets the sum of token requests broken down by month and year. Also deletes log entries older than 1 year to prevent bloat.
        /// </summary>
        /// <returns>A list of tokens grouped by year and month</returns>
        public async Task<List<TokenLogGroup>> GetMonthlyTokenSums()
        {
            if (Interlocked.Exchange(ref _deleteRun, 1) == 0)
            {
                await DeleteLogsOverOneYear();
            }

            var selectQuery = new Sql("SELECT year(RequestDate) as Year, month(RequestDate) as Month, SUM(TotalTokens) as TotalTokens FROM [OpenAITokenLog] GROUP BY year(RequestDate), month(RequestDate) ORDER BY Year DESC, Month DESC;");

            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                return await scope.Database.FetchAsync<TokenLogGroup>(selectQuery);
            }
        }

        private async Task<int> DeleteLogsOverOneYear()
        {
            var deleteQuery = new Sql($"DELETE FROM {OpenAIConfig.TokenLogTableName} WHERE DATEADD(year, 1, RequestDate) < getdate();");

            using (var scope = scopeProvider.CreateScope())
            {
                int count = await scope.Database.ExecuteAsync(deleteQuery);
                scope.Complete();

                logger.LogInformation("Deleted {count} rows from the OpenAITokenLog that were over 1 year old", count);

                return count;
            }
        }
    }
}
