using NPoco;
using Ph.EasyApply.Api.Logging.Composing;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.EasyApply.Api.Logging.Models
{
    /// <summary>
    /// Aggregated monthly totals of application log entries, for reporting and monitoring purposes.
    /// </summary>
    [TableName(ApplicationLoggingConfig.ApplicationLogMonthlyTotalsTableName)]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    public sealed class ApplicationLogMonthlyTotals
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

        [Column("TotalCount")]
        public int TotalCount { get; set; }

        [Column("SuccessCount")]
        public int SuccessCount { get; set; }

        [Column("ErrorCount")]
        public int ErrorCount { get; set; }

        [Column("DistinctGroupCount")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public int? DistinctGroupCount { get; set; }

        [Column("DistinctErrorGroupCount")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public int? DistinctErrorGroupCount { get; set; }

        [Column("LastAggregatedUtc")]
        public DateTime LastAggregatedUtc { get; set; }
    }

    /// <summary>
    /// Aggregated monthly counts of application log errors, grouped by ErrorCode, for reporting and monitoring purposes.
    /// </summary>
    [TableName(ApplicationLoggingConfig.ApplicationLogMonthlyErrorsTableName)]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    public sealed class ApplicationLogMonthlyError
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

        [Column("ErrorCode")]
        [Length(64)]
        public string ErrorCode { get; set; } = string.Empty;

        [Column("Count")]
        public int Count { get; set; }

        [Column("LastAggregatedUtc")]
        public DateTime LastAggregatedUtc { get; set; }

        [Column("AiAnalysis")]
        public string? AiAnalysis { get; set; }
    }

    /// <summary>
    /// Represents aggregated statistics for unique candidate sessions.
    /// </summary>
    public sealed class ApplicationLogSessionCounts
    {
        /// <summary>
        /// Total number of unique SubmissionGroupIds (candidate sessions) found in the period.
        /// </summary>
        public long TotalSessions { get; set; }

        /// <summary>
        /// Sessions that contain at least one successful ('S') attempt.
        /// </summary>
        public long SuccessfulSessions { get; set; }

        /// <summary>
        /// Sessions that contain ONLY errors ('E') and never resulted in a success.
        /// </summary>
        public long FailedSessions { get; set; }

        /// <summary>
        /// Calculates the percentage of unique users who successfully submitted.
        /// </summary>
        public decimal ConversionRate => TotalSessions > 0
            ? Math.Round((decimal)SuccessfulSessions / TotalSessions * 100, 1)
            : 0;

        /// <summary>
        /// Provides an empty instance for scenarios where logging is disabled.
        /// </summary>
        public static ApplicationLogSessionCounts Empty => new();
    }

    public sealed class ApplicationLogDashboardData
    {
        public ApplicationLogCounts Counts { get; set; } = ApplicationLogCounts.Empty;

        public List<ApplicationLogTimeBucketCounts> Daily { get; set; } = [];

        public List<ApplicationLogErrorCounts> TopErrors { get; set; } = [];

        public ApplicationLogSessionCounts SessionCounts { get; set; } = ApplicationLogSessionCounts.Empty;

        public List<ApplicationLogLanguageCounts> Languages { get; set; } = [];
    }
}
