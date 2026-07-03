using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Api.Logging.Composing;
using Ph.EasyApply.Api.Logging.Models;
using Ph.OpenAI;
using Ph.OpenAI.Services;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.EasyApply.Api.Logging
{
    public sealed class ApplicationLogMaintenanceService : IApplicationLogMaintenanceService
    {
        private readonly IScopeProvider scopeProvider;
        private readonly ILogger<ApplicationLogMaintenanceService> logger;
        private readonly IOpenAIChatService openAIChatService;
        private readonly OpenAIConfig openAiConfig;
        private readonly FeaturesConfig featuresConfig;

        public ApplicationLogMaintenanceService(IScopeProvider scopeProvider, ILogger<ApplicationLogMaintenanceService> logger, IOptions<FeaturesConfig> features, IOpenAIChatService openAIChatService, IOptions<OpenAIConfig> openAiConfig)
        {
            this.scopeProvider = scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.openAIChatService = openAIChatService;
            this.openAiConfig = openAiConfig.Value;
            this.featuresConfig = features.Value;
        }

        public async Task AggregatePreviousMonthAsync(DateTime? nowUtc = null, CancellationToken ct = default)
        {
            if (!featuresConfig.ApplicationsFormsEnabled) return;

            var now = EnsureUtc(nowUtc ?? DateTime.UtcNow);
            var thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            // Target the full previous calendar month
            await AggregateMonthAsync(thisMonthStart.AddMonths(-1), thisMonthStart, ct);
        }

        public async Task AggregateMonthAsync(DateTime periodStartUtc, DateTime periodEndUtc, CancellationToken ct = default)
        {
            if (!featuresConfig.ApplicationsFormsEnabled) return;

            ct.ThrowIfCancellationRequested();

            var start = EnsureUtc(periodStartUtc);
            var end = EnsureUtc(periodEndUtc);

            if (end <= start) throw new ArgumentException("periodEndUtc must be after periodStartUtc.");
            if (end > DateTime.UtcNow.AddMinutes(1)) throw new InvalidOperationException("Refusing to aggregate a period that ends in the future!");

            var year = start.Year;
            var month = start.Month;
            var aggregatedAt = DateTime.UtcNow;

            using var scope = scopeProvider.CreateScope();

            // 1) Compute & Upsert Totals
            var totals = await ComputeTotalsAsync(scope, start, end, year, month, aggregatedAt);
            await UpsertRecordAsync(scope, totals, "[Year] = @0 AND [Month] = @1", year, month);

            // 2) Compute & Upsert Error Breakdown
            var errorRows = await ComputeErrorBreakdownAsync(scope, start, end, year, month, aggregatedAt);

            foreach (var er in errorRows)
            {
                // Check if AI analysis is enabled globally before calling
                if (featuresConfig.OpenAI.ApplicationAnalyser)
                {
                    var samples = await scope.Database.FetchAsync<string>($@"
                        SELECT TOP 20 ErrorMessage
                        FROM {ApplicationLoggingConfig.ApplicationLogTableName}
                        WHERE ErrorCode = @0 AND ApplyDate >= @1 AND ApplyDate < @2 AND Status = 'E' AND ErrorMessage IS NOT NULL
                        GROUP BY ErrorMessage
                        ORDER BY COUNT(*) DESC",
                    er.ErrorCode, start, end);

                    if (samples.Count != 0)
                    {
                        er.AiAnalysis = await PerformAiErrorAnalysis(er.ErrorCode, samples, ct);
                    }
                }

                await UpsertRecordAsync(scope, er, "[Year] = @0 AND [Month] = @1 AND ErrorCode = @2", year, month, er.ErrorCode);
            }

            scope.Complete();

            logger.LogInformation("Aggregated application logs for {Year}-{Month:00} with AI Insights", year, month);
        }

        public async Task<int> PurgeWithRetentionAsync(int retentionDays, DateTime? nowUtc = null, CancellationToken ct = default)
        {
            var cutoff = EnsureUtc(nowUtc ?? DateTime.UtcNow).AddDays(-(retentionDays < 1 ? 1 : retentionDays));
            return await PurgeRawOlderThanAsync(cutoff, ct);
        }

        public async Task<int> PurgeRawOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default)
        {
            if (!featuresConfig.ApplicationsFormsEnabled) return 0;
            ct.ThrowIfCancellationRequested();

            var cutoff = EnsureUtc(cutoffUtc);

            using var scope = scopeProvider.CreateScope();
            var sql = scope.SqlContext.Sql()
                .Delete<ApplicationLogEntry>()
                .Where("ApplyDate < @0", cutoff);

            var affected = await scope.Database.ExecuteAsync(sql);
            scope.Complete();

            logger.LogInformation("Purged {Count} raw application log rows older than {CutoffUtc:o}.", affected, cutoff);
            return affected;
        }

        public async Task<string> AnalyzeRecentErrorsAsync(CancellationToken ct = default)
        {
            if (!featuresConfig.ApplicationsFormsEnabled) return "Logging disabled";

            if (!featuresConfig.OpenAI.SeoAdviser) return "AI analysis disabled";

            // 1. Get unique errors from the last 24 hours
            using var scope = scopeProvider.CreateScope(autoComplete: true);
            var recentErrors = await scope.Database.FetchAsync<string>(@"
                SELECT DISTINCT ErrorMessage 
                FROM " + ApplicationLoggingConfig.ApplicationLogTableName + @"
                WHERE Status = 'E' AND ApplyDate >= @0 AND ErrorMessage IS NOT NULL",
                        DateTime.UtcNow.AddDays(-1));

            if (recentErrors.Count == 0) return "No errors to analyze.";

            // 2. Prepare the prompt for OpenAI
            var systemPrompt = $"You are a technical analyst for an ATS (Applicant Tracking System) called {featuresConfig.ApplicationFormProvider}. " +
                               "Analyze the following list of raw error messages and provide a brief, bulleted summary for a non-technical manager. " +
                               "Identify common themes (e.g., 'Invalid CV formats', 'API timeouts'). Do not mention specific IDs.";

            var userPrompt = "Analyze these error messages:\n" + string.Join("\n- ", recentErrors);

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage(userPrompt)
            };

            // 3. Call service
            // We use a low temperature (0.2) because we want factual analysis, not creativity.
            var response = await openAIChatService.ChatCompletionAsync(messages, maxTokens: 1000, temperature: 0.2f, cancellationToken: ct);

            if (response.Success && response.ChatCompletion?.Content != null)
            {
                return response.ChatCompletion.Content[0].Text;
            }

            return "AI analysis failed or returned no content.";
        }

        // --- Private Helpers ---

        private static async Task<ApplicationLogMonthlyTotals> ComputeTotalsAsync(IScope scope, DateTime start, DateTime end, int year, int month, DateTime aggregatedAt)
        {
            return await scope.Database.SingleAsync<ApplicationLogMonthlyTotals>($@"
            SELECT @0 AS PeriodStartUtc, @1 AS PeriodEndUtc, @2 AS Year, @3 AS Month, @4 AS LastAggregatedUtc,
                   COUNT(*) AS TotalCount,
                   SUM(CASE WHEN Status = 'S' THEN 1 ELSE 0 END) AS SuccessCount,
                   SUM(CASE WHEN Status = 'E' THEN 1 ELSE 0 END) AS ErrorCount,
                   COUNT(DISTINCT SubmissionGroupId) AS DistinctGroupCount,
                   COUNT(DISTINCT CASE WHEN Status = 'E' THEN SubmissionGroupId END) AS DistinctErrorGroupCount
            FROM {ApplicationLoggingConfig.ApplicationLogTableName}
            WHERE ApplyDate >= @0 AND ApplyDate < @1", start, end, year, month, aggregatedAt);
        }

        private static async Task<List<ApplicationLogMonthlyError>> ComputeErrorBreakdownAsync(IScope scope, DateTime start, DateTime end, int year, int month, DateTime aggregatedAt)
        {
            return await scope.Database.FetchAsync<ApplicationLogMonthlyError>($@"
            SELECT @0 AS PeriodStartUtc, @1 AS PeriodEndUtc, @2 AS Year, @3 AS Month, @4 AS LastAggregatedUtc,
                   COALESCE(ErrorCode, 'Unknown') AS ErrorCode,
                   COUNT(*) AS [Count]
            FROM {ApplicationLoggingConfig.ApplicationLogTableName}
            WHERE ApplyDate >= @0 AND ApplyDate < @1 AND Status = 'E'
            GROUP BY COALESCE(ErrorCode, 'Unknown')", start, end, year, month, aggregatedAt);
        }

        private static async Task UpsertRecordAsync<T>(IScope scope, T record, string whereClause, params object[] args) where T : class
        {
            // NPoco requires the "WHERE " keyword if we are passing a partial SQL string.
            var sql = whereClause.TrimStart().StartsWith("WHERE", StringComparison.OrdinalIgnoreCase)
                ? whereClause
                : "WHERE " + whereClause;

            // NPoco standard: check for existing by unique key using the safe SQL string
            var existing = await scope.Database.SingleOrDefaultAsync<T>(sql, args);

            if (existing is null)
            {
                await scope.Database.InsertAsync(record);
            }
            else
            {
                // Reflectively set the ID from existing to the new record so Update knows the primary key
                var idProp = typeof(T).GetProperty("Id");
                idProp?.SetValue(record, idProp.GetValue(existing));
                await scope.Database.UpdateAsync(record);
            }
        }

        private async Task<string?> PerformAiErrorAnalysis(string errorCode, IEnumerable<string> samples, CancellationToken ct)
        {
            try
            {
                // The prompt now acknowledges the frequency-based input
                var systemPrompt = $"You are a senior technical analyst for the {featuresConfig.ApplicationFormProvider} ATS. " +
                                   $"The error category is '{errorCode}'. You are being provided with the top 20 most frequent unique error messages for this month. " +
                                   "Your goal is to summarize the primary root causes. Identify if the failures are due to: " +
                                   "1. User Input (e.g., data format, missing fields), " +
                                   "2. System Infrastructure (e.g., timeouts, gateway errors), " +
                                   "3. Business Logic (e.g., closed jobs). " +
                                   "Provide a summary of the most impactful issues in plain text. Keep it concise.";

                var userPrompt = $"Top 20 frequent error samples for category {errorCode}:\n- " + string.Join("\n- ", samples);

                var messages = new List<ChatMessage>
                {
                    new SystemChatMessage(systemPrompt),
                    new UserChatMessage(userPrompt)
                };

                var response = await openAIChatService.ChatCompletionWithModelAsync(messages, openAiConfig.NanoModel, maxTokens: 400, temperature: 0.2f, cancellationToken: ct);

                return response.Success && response.ChatCompletion?.Content.Count > 0
                    ? response.ChatCompletion.Content[0].Text
                    : null;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "AI application log analyser failed to analyze error messages for code {ErrorCode}", errorCode);
                return null;
            }
        }

        private static DateTime EnsureUtc(DateTime dt) => dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc).ToUniversalTime();
    }
}