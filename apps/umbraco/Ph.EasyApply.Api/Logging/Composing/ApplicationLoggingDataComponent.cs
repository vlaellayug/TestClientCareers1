using Microsoft.Extensions.Logging;
using NPoco;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.EasyApply.Api.Logging.Composing
{
    /* Creates the necessary database tables for application logging, and applies any future schema changes via migrations. */

    internal static class ApplicationLoggingConfig
    {
        public const string MigrationPlanName = "Ph.Ats.Apply.Logging";

        // Current log table
        public const string ApplicationLogTableName = "hdAtsApplicationLog";

        // Aggregate tables:
        public const string ApplicationLogMonthlyTotalsTableName = "hdAtsApplicationLogMonthlyTotals";
        public const string ApplicationLogMonthlyErrorsTableName = "hdAtsApplicationLogMonthlyErrors";
    }

    /// <summary>
    /// Extends the existing migration plan to create the monthly aggregate tables.
    /// </summary>
    public sealed class ApplicationLoggingDataComponent : IComponent
    {
        private readonly ICoreScopeProvider _coreScopeProvider;
        private readonly IMigrationPlanExecutor _migrationPlanExecutor;
        private readonly IKeyValueService _keyValueService;
        private readonly IRuntimeState _runtimeState;

        public ApplicationLoggingDataComponent(ICoreScopeProvider coreScopeProvider, IMigrationPlanExecutor migrationPlanExecutor, IKeyValueService keyValueService, IRuntimeState runtimeState)
        {
            _coreScopeProvider = coreScopeProvider;
            _migrationPlanExecutor = migrationPlanExecutor;
            _keyValueService = keyValueService;
            _runtimeState = runtimeState;
        }

        public void Initialize()
        {
            if (_runtimeState.Level < RuntimeLevel.Run)
                return;

            var migrationPlan = new MigrationPlan(ApplicationLoggingConfig.MigrationPlanName);

            // Main table:
            migrationPlan.From(string.Empty).To<AddApplicationLogTable>("ats-applylog-db");

            // Aggregate tables:
            migrationPlan.To<AddApplicationLogMonthlyTotalsTable>("ats-applylog-monthlytotals-db");
            migrationPlan.To<AddApplicationLogMonthlyErrorsTable>("ats-applylog-monthlyerrors-db");

            var upgrader = new Upgrader(migrationPlan);
            upgrader.Execute(_migrationPlanExecutor, _coreScopeProvider, _keyValueService);
        }

        public void Terminate()
        {
        }
    }

    /// <summary>
    /// Creates the application log table (initial schema).
    /// </summary>
    public sealed class AddApplicationLogTable : MigrationBase
    {
        public AddApplicationLogTable(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddApplicationLogTable));

            if (!TableExists(ApplicationLoggingConfig.ApplicationLogTableName))
            {
                Create.Table<InitialApplicationLogSchema>().Do();
                Logger.LogDebug("Created new database table {DbTable} from {Schema}.",
                    ApplicationLoggingConfig.ApplicationLogTableName,
                    nameof(InitialApplicationLogSchema));
            }

            // Indexes (SQL Server)

            // 1) Status
            const string statusIndexName = "IX_HdAtsApplicationLog_Status";
            if (!IndexExists(statusIndexName))
            {
                Create.Index(statusIndexName)
                    .OnTable(ApplicationLoggingConfig.ApplicationLogTableName)
                    .OnColumn("Status").Ascending()
                    .WithOptions().NonClustered()
                    .Do();
            }

            // 2) ApplyDate (supports retention deletes + time window queries)
            const string applyDateIndexName = "IX_HdAtsApplicationLog_ApplyDate";
            if (!IndexExists(applyDateIndexName))
            {
                Create.Index(applyDateIndexName)
                    .OnTable(ApplicationLoggingConfig.ApplicationLogTableName)
                    .OnColumn("ApplyDate").Ascending()
                    .WithOptions().NonClustered()
                    .Do();
            }

            // 3) JobId + ApplyDate (supports job-specific queries ordered by date)
            const string jobIdApplyDateIndexName = "IX_HdAtsApplicationLog_JobId_ApplyDate";
            if (!IndexExists(jobIdApplyDateIndexName))
            {
                Create.Index(jobIdApplyDateIndexName)
                    .OnTable(ApplicationLoggingConfig.ApplicationLogTableName)
                    .OnColumn("JobId").Ascending()
                    .OnColumn("ApplyDate").Ascending()
                    .WithOptions().NonClustered()
                    .Do();
            }

            // 4) JobRef + ApplyDate (supports ref-specific queries ordered by date)
            const string jobRefApplyDateIndexName = "IX_HdAtsApplicationLog_JobRef_ApplyDate";
            if (!IndexExists(jobRefApplyDateIndexName))
            {
                Create.Index(jobRefApplyDateIndexName)
                    .OnTable(ApplicationLoggingConfig.ApplicationLogTableName)
                    .OnColumn("JobRef").Ascending()
                    .OnColumn("ApplyDate").Ascending()
                    .WithOptions().NonClustered()
                    .Do();
            }

            // 5) Status + ApplyDate (supports "errors in last N days" queries)
            const string statusApplyDateIndexName = "IX_HdAtsApplicationLog_Status_ApplyDate";
            if (!IndexExists(statusApplyDateIndexName))
            {
                Create.Index(statusApplyDateIndexName)
                    .OnTable(ApplicationLoggingConfig.ApplicationLogTableName)
                    .OnColumn("Status").Ascending()
                    .OnColumn("ApplyDate").Ascending()
                    .WithOptions().NonClustered()
                    .Do();
            }
        }

        /// <summary>
        /// Initial schema for ATS application submission logging.
        /// Not to be used as a DTO.
        /// </summary>
        [TableName(ApplicationLoggingConfig.ApplicationLogTableName)]
        [PrimaryKey("ApplicationId", AutoIncrement = false)]
        [ExplicitColumns]
        internal sealed class InitialApplicationLogSchema
        {
            /// <summary>
            /// Unique ID for this submission attempt (your "row id").
            /// </summary>
            [PrimaryKeyColumn(AutoIncrement = false)]
            [Column("ApplicationId")]
            [Length(64)]
            public string ApplicationId { get; set; } = string.Empty;

            /// <summary>
            /// ATS Job ID of the job being applied for.
            /// </summary>
            [Column("JobId")]
            [Length(128)]
            public string JobId { get; set; } = string.Empty;

            /// <summary>
            /// ATS Job Reference of the job being applied for.
            /// </summary>
            [Column("JobRef")]
            [Length(128)]
            public string JobRef { get; set; } = string.Empty;

            /// <summary>
            /// Language/culture code, e.g. en_US or es.
            /// </summary>
            [Column("LangCode")]
            [Length(14)]
            public string LangCode { get; set; } = string.Empty;

            /// <summary>
            /// Date application attempt was made (store as UTC).
            /// </summary>
            [Column("ApplyDate")]
            public DateTime ApplyDate { get; set; }

            /// <summary>
            /// 'S' for Success, 'E' for Error.
            /// Stored as a 1-character string for portability across DB providers.
            /// </summary>
            [Column("Status")]
            [Length(1)]
            public string Status { get; set; } = "E";

            /// <summary>
            /// Correlator/group ID (from cookie grouping).
            /// </summary>
            [Column("SubmissionGroupId")]
            [NullSetting(NullSetting = NullSettings.Null)]
            [Length(64)]
            public string? SubmissionGroupId { get; set; }

            /// <summary>
            /// Normalised error code (e.g. "InvalidRequest", "UpstreamSubmitFailed").
            /// Null for success rows.
            /// </summary>
            [Column("ErrorCode")]
            [NullSetting(NullSetting = NullSettings.Null)]
            [Length(64)]
            public string? ErrorCode { get; set; }

            /// <summary>
            /// Safe/sanitised error message (be careful not to persist PI if upstream echoes user input).
            /// Null for success rows.
            /// </summary>
            [Column("ErrorMessage")]
            [NullSetting(NullSetting = NullSettings.Null)]
            [Length(512)]
            public string? ErrorMessage { get; set; }

            /// <summary>
            /// Optional HTTP status code from downstream/remote system.
            /// </summary>
            [Column("UpstreamStatus")]
            [NullSetting(NullSetting = NullSettings.Null)]
            public int? UpstreamStatus { get; set; }
        }
    }

    /// <summary>
    /// Creates monthly totals table.
    /// </summary>
    public sealed class AddApplicationLogMonthlyTotalsTable : MigrationBase
    {
        public AddApplicationLogMonthlyTotalsTable(IMigrationContext context) : base(context) { }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddApplicationLogMonthlyTotalsTable));

            if (!TableExists(ApplicationLoggingConfig.ApplicationLogMonthlyTotalsTableName))
            {
                Create.Table<InitialMonthlyTotalsSchema>().Do();
                Logger.LogDebug("Created new database table {DbTable} from {Schema}.",
                    ApplicationLoggingConfig.ApplicationLogMonthlyTotalsTableName,
                    nameof(InitialMonthlyTotalsSchema));
            }

            // Unique index on (Year, Month)
            const string uxYearMonth = "IX_HdAtsAppLogMonthlyTotals_Year_Month";
            if (!IndexExists(uxYearMonth))
            {
                Create.Index(uxYearMonth)
                    .OnTable(ApplicationLoggingConfig.ApplicationLogMonthlyTotalsTableName)
                    .OnColumn("Year").Ascending()
                    .OnColumn("Month").Ascending()
                    .WithOptions().Unique()
                    .Do();
            }

            // Optional: index on PeriodStartUtc for convenience if you query by date
            const string ixPeriodStart = "IX_HdAtsAppLogMonthlyTotals_PeriodStartUtc";
            if (!IndexExists(ixPeriodStart))
            {
                Create.Index(ixPeriodStart)
                    .OnTable(ApplicationLoggingConfig.ApplicationLogMonthlyTotalsTableName)
                    .OnColumn("PeriodStartUtc").Ascending()
                    .WithOptions().NonClustered()
                    .Do();
            }
        }

        [TableName(ApplicationLoggingConfig.ApplicationLogMonthlyTotalsTableName)]
        [PrimaryKey("Id", AutoIncrement = true)]
        [ExplicitColumns]
        internal sealed class InitialMonthlyTotalsSchema
        {
            [PrimaryKeyColumn(AutoIncrement = true)]
            [Column("Id")]
            public int Id { get; set; }

            /// <summary>UTC start of month (e.g. 2026-02-01 00:00:00Z).</summary>
            [Column("PeriodStartUtc")]
            public DateTime PeriodStartUtc { get; set; }

            /// <summary>UTC start of next month (exclusive end).</summary>
            [Column("PeriodEndUtc")]
            public DateTime PeriodEndUtc { get; set; }

            [Column("Year")]
            public int Year { get; set; }

            [Column("Month")]
            public int Month { get; set; } // 1-12

            [Column("TotalCount")]
            public int TotalCount { get; set; }

            [Column("SuccessCount")]
            public int SuccessCount { get; set; }

            [Column("ErrorCount")]
            public int ErrorCount { get; set; }

            /// <summary>
            /// Distinct SubmissionGroupId count (optional but useful for "candidate journeys").
            /// </summary>
            [Column("DistinctGroupCount")]
            [NullSetting(NullSetting = NullSettings.Null)]
            public int? DistinctGroupCount { get; set; }

            /// <summary>
            /// Distinct SubmissionGroupId count where at least one error occurred (optional).
            /// </summary>
            [Column("DistinctErrorGroupCount")]
            [NullSetting(NullSetting = NullSettings.Null)]
            public int? DistinctErrorGroupCount { get; set; }

            [Column("LastAggregatedUtc")]
            public DateTime LastAggregatedUtc { get; set; }
        }
    }

    /// <summary>
    /// Creates monthly error breakdown table.
    /// </summary>
    public sealed class AddApplicationLogMonthlyErrorsTable : MigrationBase
    {
        public AddApplicationLogMonthlyErrorsTable(IMigrationContext context) : base(context) { }

        protected override void Migrate()
        {
            Logger.LogDebug("Running DB migration {MigrationStep}", nameof(AddApplicationLogMonthlyErrorsTable));

            if (!TableExists(ApplicationLoggingConfig.ApplicationLogMonthlyErrorsTableName))
            {
                Create.Table<InitialMonthlyErrorsSchema>().Do();
                Logger.LogDebug("Created new database table {DbTable} from {Schema}.",
                    ApplicationLoggingConfig.ApplicationLogMonthlyErrorsTableName,
                    nameof(InitialMonthlyErrorsSchema));
            }

            // Unique index on (Year, Month, ErrorCode)
            const string uxYearMonthCode = "UX_HdAtsAppLogMonthlyErrors_Year_Month_ErrorCode";
            if (!IndexExists(uxYearMonthCode))
            {
                Create.Index(uxYearMonthCode)
                    .OnTable(ApplicationLoggingConfig.ApplicationLogMonthlyErrorsTableName)
                    .OnColumn("Year").Ascending()
                    .OnColumn("Month").Ascending()
                    .OnColumn("ErrorCode").Ascending()
                    .WithOptions().Unique()
                    .Do();
            }

            // Helpful index for "top error codes for month"
            const string ixYearMonthCount = "IX_HdAtsAppLogMonthlyErrors_Year_Month_Count";
            if (!IndexExists(ixYearMonthCount))
            {
                Create.Index(ixYearMonthCount)
                    .OnTable(ApplicationLoggingConfig.ApplicationLogMonthlyErrorsTableName)
                    .OnColumn("Year").Ascending()
                    .OnColumn("Month").Ascending()
                    .OnColumn("Count").Descending()
                    .WithOptions().NonClustered()
                    .Do();
            }
        }

        [TableName(ApplicationLoggingConfig.ApplicationLogMonthlyErrorsTableName)]
        [PrimaryKey("Id", AutoIncrement = true)]
        [ExplicitColumns]
        internal sealed class InitialMonthlyErrorsSchema
        {
            [PrimaryKeyColumn(AutoIncrement = true)]
            [Column("Id")]
            public int Id { get; set; }

            [Column("PeriodStartUtc")]
            public DateTime PeriodStartUtc { get; set; }

            [Column("PeriodEndUtc")]
            public DateTime PeriodEndUtc { get; set; }

            [Column("Year")]
            public int Year { get; set; }

            [Column("Month")]
            public int Month { get; set; }

            /// <summary>
            /// Normalised error code (enum name, e.g. "InvalidRequest", "UpstreamSubmitFailed").
            /// </summary>
            [Column("ErrorCode")]
            [Length(64)]
            public string ErrorCode { get; set; } = string.Empty;

            /// <summary>
            /// Number of errors with this ErrorCode during the month.
            /// </summary>
            [Column("Count")]
            public int Count { get; set; }

            [Column("LastAggregatedUtc")]
            public DateTime LastAggregatedUtc { get; set; }

            /// <summary>
            /// Used for optional AI analysis of recent errors (e.g. common themes, suggested fixes).
            /// </summary>
            [Column("AiAnalysis")]
            [NullSetting(NullSetting = NullSettings.Null)]
            [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
            public string? AiAnalysis { get; set; }
        }
    }
}