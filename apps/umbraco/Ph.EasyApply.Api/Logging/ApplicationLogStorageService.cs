using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NPoco;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;
using Ph.EasyApply.Api.Logging.Composing;
using Ph.EasyApply.Api.Logging.Models;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.EasyApply.Api.Logging
{
    /// <summary>
    /// Stores application log data in a SQL database using NPoco. 
    /// This service is responsible for inserting log entries, searching log entries with filters, deleting old log entries for retention, and providing data for reports and dashboards.
    /// </summary>
    public sealed class ApplicationLogStorageService : IApplicationLogStorageService
    {
        private readonly IScopeProvider scopeProvider;
        private readonly ILogger<ApplicationLogStorageService> logger;
        private readonly bool isEnabled;
        private readonly IAppPolicyCache runtimeCache;

        public ApplicationLogStorageService(IScopeProvider scopeProvider, IOptions<FeaturesConfig> features, ILogger<ApplicationLogStorageService> logger, AppCaches appCaches)
        {
            this.scopeProvider = scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));
            this.logger = logger;
            isEnabled = features.Value.ApplicationsFormsEnabled;
            this.runtimeCache = appCaches.RuntimeCache;
        }

        // --- WRITE OPERATIONS ---

        public async Task InsertAsync(ApplicationLogEntry entry, CancellationToken ct = default)
        {
            if (!isEnabled)
            {
                logger.LogWarning("Attempted to insert application log entry, but logging is disabled. Entry: {@Entry}", entry);
                return;
            }

            ArgumentNullException.ThrowIfNull(entry);
            ct.ThrowIfCancellationRequested();

            entry.ApplyDateUtc = EnsureUtc(entry.ApplyDateUtc);

            if (entry.Status is not (ApplicationLogEntry.ErrorStatus or ApplicationLogEntry.SuccessStatus))
            {
                throw new ArgumentOutOfRangeException(nameof(entry), $"Status must be '{ApplicationLogEntry.ErrorStatus}' or '{ApplicationLogEntry.SuccessStatus}'.");
            }

            // Maintain invariants
            if (entry.Status == ApplicationLogEntry.SuccessStatus)
            {
                entry.ErrorCode = null;
                entry.ErrorMessage = null;
                entry.UpstreamStatus = null;
            }
            else if (string.IsNullOrWhiteSpace(entry.ErrorCode))
            {
                entry.ErrorCode = "Unexpected";
            }

            using var scope = scopeProvider.CreateScope();
            await scope.Database.InsertAsync(entry);
            scope.Complete();
        }

        public async Task<int> DeleteOlderThanAsync(DateTime olderThanUtc, CancellationToken ct = default)
        {
            if (!isEnabled) return 0;
            ct.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope();
            var sql = scope.SqlContext.Sql()
                .Delete<ApplicationLogEntry>()
                .Where("ApplyDate < @0", EnsureUtc(olderThanUtc));

            var affected = await scope.Database.ExecuteAsync(sql);
            scope.Complete();
            return affected;
        }

        // --- SEARCH & EXPORT ---

        public async Task<Page<ApplicationLogEntry>> SearchAsync(ApplicationLogSearchQuery query, CancellationToken ct = default)
        {
            if (!isEnabled) return new Page<ApplicationLogEntry> { CurrentPage = query.Page, ItemsPerPage = query.ItemsPerPage };

            ct.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope(autoComplete: true);
            var sql = BuildSearchSql(scope, query);

            return await scope.Database.PageAsync<ApplicationLogEntry>(query.Page, query.ItemsPerPage, sql);
        }

        public async Task<List<ApplicationLogEntry>> GetExportDataAsync(ApplicationLogSearchQuery query, CancellationToken ct = default)
        {
            if (!isEnabled) return [];

            ct.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope(autoComplete: true);
            var sql = BuildSearchSql(scope, query);

            return await scope.Database.FetchAsync<ApplicationLogEntry>(sql);
        }

        // --- DASHBOARD & ANALYTICS ---

        public async Task<List<string>> GetDistinctErrorCodesAsync(CancellationToken ct = default)
        {
            if (!isEnabled) return [];

            ct.ThrowIfCancellationRequested();

            // Cache key specific to this dataset
            const string cacheKey = "AtsApplicationLog_DistinctErrorCodes";

            // Cache for 2 minutes. It will automatically fetch from DB if the cache expires or is empty.
            return await runtimeCache.GetCacheItemAsync(cacheKey, async () =>
            {
                using var scope = scopeProvider.CreateScope(autoComplete: true);
                var sql = scope.SqlContext.Sql()
                    .Select("DISTINCT ErrorCode")
                    .From(ApplicationLoggingConfig.ApplicationLogTableName)
                    .Where("ErrorCode IS NOT NULL AND ErrorCode <> ''")
                    .OrderBy("ErrorCode");

                return await scope.Database.FetchAsync<string>(sql);
            }, 2);
        }

        public async Task<List<string>> GetDistinctLanguageCodesAsync(CancellationToken ct = default)
        {
            if (!isEnabled) return [];
            ct.ThrowIfCancellationRequested();

            const string cacheKey = "AtsApplicationLog_DistinctLanguageCodes";

            return await runtimeCache.GetCacheItemAsync(cacheKey, async () =>
            {
                using var scope = scopeProvider.CreateScope(autoComplete: true);
                var sql = scope.SqlContext.Sql()
                    .Select("DISTINCT LangCode")
                    .From(ApplicationLoggingConfig.ApplicationLogTableName)
                    .Where("LangCode IS NOT NULL AND LangCode <> ''")
                    .OrderBy("LangCode");

                return await scope.Database.FetchAsync<string>(sql);
            }, 2);
        }

        // --- HISTORICAL AGGREGATES ---

        public async Task<List<ApplicationLogMonthlyTotals>> GetMonthlyTotalsAsync(CancellationToken ct = default)
        {
            if (!isEnabled) return [];

            ct.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope(autoComplete: true);
            return await scope.Database.FetchAsync<ApplicationLogMonthlyTotals>(
                scope.SqlContext.Sql().Select("*").From<ApplicationLogMonthlyTotals>()
                    .OrderByDescending("Year").OrderByDescending("Month")
            );
        }

        public async Task<List<ApplicationLogMonthlyError>> GetMonthlyErrorsAsync(int year, int month, CancellationToken ct = default)
        {
            if (!isEnabled) return [];

            ct.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope(autoComplete: true);
            return await scope.Database.FetchAsync<ApplicationLogMonthlyError>(
                scope.SqlContext.Sql().Select("*").From<ApplicationLogMonthlyError>()
                    .Where("Year = @0 AND Month = @1", year, month)
                    .OrderByDescending("Count")
            );
        }

        public async Task<ApplicationLogDashboardData> GetDashboardDataBatchAsync(DateTime fromUtc, DateTime toUtc, int maxRows = 15, string? jobId = null, string? jobRef = null, CancellationToken ct = default)
        {
            if (!isEnabled) return new ApplicationLogDashboardData();

            ct.ThrowIfCancellationRequested();

            using var scope = scopeProvider.CreateScope(autoComplete: true);

            // Abstract the SQL differences
            var isSqlite = scope.SqlContext.SqlSyntax.ProviderName.Contains("SQLite", StringComparison.OrdinalIgnoreCase);
            var dateBucketSyntax = isSqlite ? "date(ApplyDate)" : "CAST(ApplyDate AS DATE)";
            var topSyntax = isSqlite ? "" : $"TOP({maxRows})";
            var limitSyntax = isSqlite ? $"LIMIT {maxRows}" : "";

            // Safely build parameter arrays across multiple queries
            var jobFilters = "";
            var args = new List<object> { EnsureUtc(fromUtc), EnsureUtc(toUtc) };
            var pIdx = 2;

            if (!string.IsNullOrWhiteSpace(jobId))
            {
                jobFilters += $" AND JobId = @{pIdx++}";
                args.Add(jobId.Trim());
            }

            if (!string.IsNullOrWhiteSpace(jobRef))
            {
                jobFilters += $" AND JobRef = @{pIdx++}";
                args.Add(jobRef.Trim());
            }

            // --- BATCH 1: First 4 Result Sets ---
            var sqlBatch1 = $@"
                -- 1. Counts
                SELECT COUNT(*) AS Total, 
                       SUM(CASE WHEN Status = '{ApplicationLogEntry.SuccessStatus}' THEN 1 ELSE 0 END) AS Success, 
                       SUM(CASE WHEN Status = '{ApplicationLogEntry.ErrorStatus}' THEN 1 ELSE 0 END) AS Error
                FROM {ApplicationLoggingConfig.ApplicationLogTableName}
                    WHERE ApplyDate >= @0 AND ApplyDate < @1 {jobFilters};

                -- 2. Daily Counts
                SELECT {dateBucketSyntax} AS Bucket,
                       COUNT(*) AS Total,
                       SUM(CASE WHEN Status = '{ApplicationLogEntry.SuccessStatus}' THEN 1 ELSE 0 END) AS Success,
                       SUM(CASE WHEN Status = '{ApplicationLogEntry.ErrorStatus}' THEN 1 ELSE 0 END) AS Error
                FROM {ApplicationLoggingConfig.ApplicationLogTableName}
                    WHERE ApplyDate >= @0 AND ApplyDate < @1 {jobFilters}
                GROUP BY {dateBucketSyntax}
                ORDER BY Bucket ASC;

                -- 3. Top Errors
                SELECT {topSyntax} 
                       COALESCE(ErrorCode, 'Unknown') AS ErrorCode, 
                       COALESCE(UpstreamStatus, 0) AS UpstreamStatus, 
                       COUNT(*) AS Count
                FROM {ApplicationLoggingConfig.ApplicationLogTableName}
                WHERE ApplyDate >= @0 AND ApplyDate < @1 AND Status = '{ApplicationLogEntry.ErrorStatus}' {jobFilters}
                GROUP BY COALESCE(ErrorCode, 'Unknown'), COALESCE(UpstreamStatus, 0)
                ORDER BY Count DESC
                {limitSyntax};

                -- 4. Session Counts
                SELECT 
                    COUNT(*) AS TotalSessions,
                    SUM(CASE WHEN HasSuccess = 1 THEN 1 ELSE 0 END) AS SuccessfulSessions,
                    SUM(CASE WHEN HasSuccess = 0 THEN 1 ELSE 0 END) AS FailedSessions
                FROM (
                    SELECT 
                        SubmissionGroupId,
                        MAX(CASE WHEN Status = '{ApplicationLogEntry.SuccessStatus}' THEN 1 ELSE 0 END) AS HasSuccess
                    FROM {ApplicationLoggingConfig.ApplicationLogTableName}
                    WHERE ApplyDate >= @0 AND ApplyDate < @1 {jobFilters}
                    GROUP BY SubmissionGroupId
                ) AS SessionSummary;
            ";

                    // --- BATCH 2: The 5th Result Set ---
                    var sqlBatch2 = $@"SELECT LangCode, 
                       COUNT(*) AS Total, 
                       SUM(CASE WHEN Status = '{ApplicationLogEntry.SuccessStatus}' THEN 1 ELSE 0 END) AS Success, 
                       SUM(CASE WHEN Status = '{ApplicationLogEntry.ErrorStatus}' THEN 1 ELSE 0 END) AS Error
                FROM {ApplicationLoggingConfig.ApplicationLogTableName}
                    WHERE ApplyDate >= @0 AND ApplyDate < @1 {jobFilters}
                GROUP BY LangCode
                ORDER BY Total DESC;
            ";

            var result = new ApplicationLogDashboardData();
            var paramArray = args.ToArray();

            // NPoco FetchMultipleAsync returns a Tuple of lists (Max 4 types)
            var batch1 = await scope.Database.FetchMultipleAsync<ApplicationLogCounts, ApplicationLogTimeBucketCounts, ApplicationLogErrorCounts, ApplicationLogSessionCounts>(sqlBatch1, paramArray);

            // Fetch the 5th result set normally
            var batch2 = await scope.Database.FetchAsync<ApplicationLogLanguageCounts>(sqlBatch2, paramArray);

            // Map the Tuples back to our DTO
            // Note: NPoco returns List<T> even for single-row queries, so we use FirstOrDefault()
            result.Counts = batch1.Item1.FirstOrDefault() ?? ApplicationLogCounts.Empty;
            result.Daily = batch1.Item2;
            result.TopErrors = batch1.Item3;
            result.SessionCounts = batch1.Item4.FirstOrDefault() ?? ApplicationLogSessionCounts.Empty;
            result.Languages = batch2;

            return result;
        }


        public async Task<ApplicationLogMonthlyTotals> GetCurrentMonthTotalsAsync(CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var startOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            using var scope = scopeProvider.CreateScope(autoComplete: true);

            // Pass ALL THREE parameters: @0 (Year), @1 (Month), and @2 (Date for WHERE clause)
            var totals = await scope.Database.SingleAsync<ApplicationLogMonthlyTotals>($@"
                SELECT @0 AS Year, @1 AS Month, 
                    COUNT(*) AS TotalCount,
                    SUM(CASE WHEN Status = '{ApplicationLogEntry.SuccessStatus}' THEN 1 ELSE 0 END) AS SuccessCount,
                    SUM(CASE WHEN Status = '{ApplicationLogEntry.ErrorStatus}' THEN 1 ELSE 0 END) AS ErrorCount,
                    COUNT(DISTINCT SubmissionGroupId) AS DistinctGroupCount,
                    COUNT(DISTINCT CASE WHEN Status = '{ApplicationLogEntry.ErrorStatus}' THEN SubmissionGroupId END) AS DistinctErrorGroupCount
                FROM {ApplicationLoggingConfig.ApplicationLogTableName}
                    WHERE ApplyDate >= @2",
                now.Year,   
                now.Month,  
                startOfMonth
            );

            return totals;
        }

        // --- PRIVATE HELPERS ---

        private static Sql<ISqlContext> BuildSearchSql(IScope scope, ApplicationLogSearchQuery query)
        {
            var sql = scope.SqlContext.Sql().Select<ApplicationLogEntry>().From<ApplicationLogEntry>();

            // 1. Internal Status (S or E)
            if (!string.IsNullOrWhiteSpace(query.Status))
                sql.Where("Status = @0", query.Status.Trim());

            // 2. Upstream Status (Fixes the "Unexpected" 7 vs 1 issue)
            if (query.UpstreamStatus.HasValue)
            {
                // If 0, we want Local errors (matches 0 or NULL)
                if (query.UpstreamStatus.Value == 0)
                    sql.Where("(UpstreamStatus = 0 OR UpstreamStatus IS NULL)");
                else
                    sql.Where("UpstreamStatus = @0", query.UpstreamStatus.Value);
            }

            // 3. Error Code (Fixes the "CandidateMissing" 50 vs 12 issue)
            // We add a check for the string "null" which sometimes creeps in from JS
            if (!string.IsNullOrWhiteSpace(query.ErrorCode) && query.ErrorCode != "null")
                sql.Where("ErrorCode = @0", query.ErrorCode.Trim());


            if (!string.IsNullOrWhiteSpace(query.SubmissionGroupId)) sql.Where("SubmissionGroupId = @0", query.SubmissionGroupId.Trim());
            if (!string.IsNullOrWhiteSpace(query.LangCode)) sql.Where("LangCode = @0", query.LangCode.Trim());
            if (!string.IsNullOrWhiteSpace(query.JobId)) sql.Where("JobId = @0", query.JobId.Trim());
            if (!string.IsNullOrWhiteSpace(query.JobRef)) sql.Where("JobRef = @0", query.JobRef.Trim());

            if (!string.IsNullOrWhiteSpace(query.ErrorMessage))
            {
                sql.Where("ErrorMessage LIKE @0", $"%{query.ErrorMessage.Trim()}%");
            }

            if (!query.FromDate.HasValue && query.DaysBack.HasValue)
            {
                query.FromDate = DateTime.UtcNow.Date.AddDays(-query.DaysBack.Value);
            }

            if (query.FromDate.HasValue) sql.Where("ApplyDate >= @0", EnsureUtc(query.FromDate.Value));

            if (query.ToDate.HasValue)
            {
                var endOfDay = query.ToDate.Value.Date.AddDays(1).AddTicks(-1);
                sql.Where("ApplyDate <= @0", EnsureUtc(endOfDay));
            }

            sql.OrderByDescending("ApplyDate");

            return sql;
        }

        private static DateTime EnsureUtc(DateTime dt) => dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc).ToUniversalTime();
    }
}