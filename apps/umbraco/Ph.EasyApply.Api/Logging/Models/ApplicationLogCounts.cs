using NPoco;

namespace Ph.EasyApply.Api.Logging.Models
{
    /// <summary>
    /// Aggregated counts for a time window.
    /// </summary>
    [ExplicitColumns]
    public class ApplicationLogCounts
    {
        [Column("Total")]
        public int Total { get; set; }

        [Column("Success")]
        public int Success { get; set; }

        [Column("Error")]
        public int Error { get; set; }

        public static ApplicationLogCounts Empty => new();
    }

    [ExplicitColumns]
    public sealed class ApplicationLogLanguageCounts : ApplicationLogCounts
    {
        [Column("LangCode")]
        public string LangCode { get; set; } = "default";
    }

    /// <summary>
    /// Time-bucketed counts (e.g. per day).
    /// </summary>
    [ExplicitColumns]
    public sealed class ApplicationLogTimeBucketCounts : ApplicationLogCounts
    {
        [Column("Bucket")]
        public DateTime Bucket { get; set; } // date (UTC)
    }

    /// <summary>
    /// Aggregated error counts (e.g. per ErrorCode).
    /// </summary>
    [ExplicitColumns]
    public sealed class ApplicationLogErrorCounts
    {
        [Column("ErrorCode")]
        public string ErrorCode { get; set; } = string.Empty;

        [Column("Count")]
        public int Count { get; set; }

        [Column("UpstreamStatus")]
        public int? UpstreamStatus { get; set; }
    }
}
