using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// Represents a job alert run
    /// </summary>
    [TableName(JobAlertConfig.JobAlertRunTableName)]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    public sealed class JobAlertRun
    {
        /// <summary>
        /// The unique identifier for this run
        /// </summary>
        [PrimaryKeyColumn(AutoIncrement = true)]
        [Column("Id")]
        public int Id { get; set; }

        /// <summary>
        /// The date/time this run starts
        /// </summary>
        [Column("StartDate")]
        public DateTime StartDate { get; set; } = DateTime.Now;

        /// <summary>
        /// The date this run start
        /// </summary>
        [Column("SendDate")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? SendDate { get; set; }

        /// <summary>
        /// The date this run ended
        /// </summary>
        [Column("FinishDate")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? FinishDate { get; set; }

        /// <summary>
        /// The total of all emails sent in this run
        /// </summary>
        [Column("EmailsSent")]
        public int EmailsSent { get; set; }

        /// <summary>
        /// A count of how many times emails failed to be sent in this run
        /// </summary>
        [Column("FailedCount")]
        public int FailedCount { get; set; }

        /// <summary>
        /// How many inactive accounts were deleted by the maintenance service
        /// </summary>
        [Column("Deleted")]
        public int Deleted { get; set; }

        /// <summary>
        /// Whether it completed succesfully
        /// </summary>
        [Column("Completed")]
        public bool Completed { get; set; }

        /// <summary>
        /// Optional information message
        /// </summary>
        [Column("Message")]
        [Length(512)]
        public string Message { get; set; } = string.Empty;

        public override string ToString() => $"Id: {Id}, StartDate: {StartDate}, SendDate: {SendDate}, FinishDate: {FinishDate}, Sent: {EmailsSent}, Failed: {FailedCount}";
    }
}
