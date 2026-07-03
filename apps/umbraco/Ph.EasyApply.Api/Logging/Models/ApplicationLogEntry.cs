using NPoco;
using Ph.EasyApply.Api.Logging.Composing;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.EasyApply.Api.Logging.Models
{
    /// <summary>
    /// DTO for the application submission attempt log table.
    /// </summary>
    /// <remarks>
    /// Maps to the table created by the Umbraco migration: <see cref="ApplicationLoggingConfig.ApplicationLogTableName"/>
    /// </remarks>
    [TableName(ApplicationLoggingConfig.ApplicationLogTableName)]
    [PrimaryKey("ApplicationId", AutoIncrement = false)]
    [ExplicitColumns]
    public sealed class ApplicationLogEntry
    {
        public const string ErrorStatus = "E";

        public const string SuccessStatus = "S";

        [PrimaryKeyColumn(AutoIncrement = false)]
        [Column("ApplicationId")]
        [Length(64)]
        public string ApplicationId { get; set; } = string.Empty;

        [Column("JobId")]
        [Length(128)]
        public string JobId { get; set; } = string.Empty;

        [Column("JobRef")]
        [Length(128)]
        public string JobRef { get; set; } = string.Empty;

        [Column("LangCode")]
        [Length(14)]
        public string LangCode { get; set; } = string.Empty;

        [Column("ApplyDate")]
        public DateTime ApplyDateUtc { get; set; }

        /// <summary>
        /// 'S' success, 'E' error.
        /// </summary>
        [Column("Status")]
        [Length(1)]
        public string Status { get; set; } = ErrorStatus;

        [Column("SubmissionGroupId")]
        [NullSetting(NullSetting = NullSettings.Null)]
        [Length(64)]
        public string? SubmissionGroupId { get; set; }

        /// <summary>
        /// Normalised error code (e.g. "InvalidRequest", "UpstreamSubmitFailed"). Null on success.
        /// </summary>
        [Column("ErrorCode")]
        [NullSetting(NullSetting = NullSettings.Null)]
        [Length(64)]
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Sanitised/PI-safe message. Null on success.
        /// </summary>
        [Column("ErrorMessage")]
        [NullSetting(NullSetting = NullSettings.Null)]
        [Length(512)]
        public string? ErrorMessage { get; set; }

        [Column("UpstreamStatus")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public int? UpstreamStatus { get; set; }

        public override string ToString()
        {
            return $"ApplicationId={ApplicationId}, JobId={JobId}, JobRef={JobRef}, Status={Status}, ApplyDateUtc={ApplyDateUtc:O}, ErrorCode={ErrorCode}, UpstreamStatus={UpstreamStatus}";
        }
    }
}