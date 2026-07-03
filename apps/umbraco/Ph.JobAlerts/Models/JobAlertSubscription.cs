using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// Represents the table that contains job alert subscriptions
    /// </summary>
    [TableName(JobAlertConfig.JobAlertTableName)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public sealed class JobAlertSubscription
    {
        /// <summary>
        /// The unique identifier for this subscription
        /// </summary>
        [PrimaryKeyColumn(AutoIncrement = false)]
        [Column("Id")]
        public Guid Id { get; set; }

        /// <summary>
        /// The email address alerts should be sent to
        /// </summary>
        [Column("Email")]
        [Length(256)]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets the culture for which the subscription was made
        /// </summary>
        [Column("Culture")]
        [Length(14)]
        public string Culture { get; set; } = string.Empty;

        /// <summary>
        /// The date this subscription was first created
        /// </summary>
        [Column("CreateDate")]
        public DateTime CreateDate { get; set; }

        /// <summary>
        /// The search query used to populate jobs for this subscription
        /// </summary>
        [Column("Query")]
        [Length(2048)]
        public string Query { get; set; } = string.Empty;

        /// <summary>
        /// Whether the subscription has been activated and should be run
        /// </summary>
        [Column("Active")]
        public bool Active { get; set; }

        /// <summary>
        /// The date (if any) that emails were last sent for this subscription
        /// </summary>
        [Column("LastSendDate")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? LastSendDate { get; set; }

        /// <summary>
        /// The running total of all emails sent from this subscription
        /// </summary>
        [Column("EmailsSent")]
        public int EmailsSent { get; set; }

        /// <summary>
        /// A rolling count of how many times emails failed to be sent from this account
        /// </summary>
        [Column("FailedCount")]
        public int FailedCount { get; set; }

        public override string ToString() => $"Id: {Id}, Email: {Email}, Active?: {Active}, Culture: {Culture}";
    }
}
