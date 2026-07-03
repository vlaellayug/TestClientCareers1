using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// One row per "alert to send" — the durable queue that decouples evaluation from delivery.
    /// </summary>
    /// <remarks>
    /// Rows are inserted by the enqueue phase (one per subscription with matching jobs for the run's bucket date)
    /// and drained by the send phase. The unique index <c>(SubscriptionId, BucketDate)</c> guarantees that a re-run
    /// of the cycle on the same day does not produce duplicate sends.
    /// </remarks>
    [TableName(JobAlertConfig.JobAlertPendingSendTableName)]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    public sealed class JobAlertPendingSend
    {
        [PrimaryKeyColumn(AutoIncrement = true)]
        [Column("Id")]
        public long Id { get; set; }

        [Column("SubscriptionId")]
        public Guid SubscriptionId { get; set; }

        /// <summary>
        /// Logical "day this alert belongs to" — used as the second half of the idempotency key.
        /// </summary>
        [Column("BucketDate")]
        public DateTime BucketDate { get; set; }

        /// <summary>
        /// Current status of this work item (see <see cref="JobAlertPendingSendStatus"/>).
        /// </summary>
        [Column("Status")]
        public byte Status { get; set; }

        [Column("AttemptCount")]
        public int AttemptCount { get; set; }

        [Column("NextAttemptAt")]
        public DateTime NextAttemptAt { get; set; }

        [Column("LastError")]
        [NullSetting(NullSetting = NullSettings.Null)]
        [Length(512)]
        public string? LastError { get; set; }

        /// <summary>
        /// Serialized <see cref="IJobAlert"/> payload so retries don't have to re-query the job index.
        /// </summary>
        [Column("PayloadJson")]
        [NullSetting(NullSetting = NullSettings.Null)]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        public string? PayloadJson { get; set; }

        [Column("CorrelationId")]
        public Guid CorrelationId { get; set; }

        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; }

        [Column("UpdatedAt")]
        public DateTime UpdatedAt { get; set; }

        public override string ToString() => $"Id: {Id}, SubscriptionId: {SubscriptionId}, BucketDate: {BucketDate:yyyy-MM-dd}, Status: {(JobAlertPendingSendStatus)Status}, Attempts: {AttemptCount}";
    }

    /// <summary>
    /// Lifecycle states for a row in <see cref="JobAlertPendingSend"/>.
    /// </summary>
    public enum JobAlertPendingSendStatus : byte
    {
        /// <summary>Waiting to be sent (next attempt is due at or after <see cref="JobAlertPendingSend.NextAttemptAt"/>).</summary>
        Pending = 0,

        /// <summary>Currently claimed by a worker.</summary>
        InFlight = 1,

        /// <summary>Successfully sent — kept for a short period for diagnostics, then purged by maintenance.</summary>
        Sent = 2,

        /// <summary>Last attempt failed; will retry after <see cref="JobAlertPendingSend.NextAttemptAt"/>.</summary>
        Failed = 3,

        /// <summary>Exhausted retries or hit a permanent failure — manual intervention only.</summary>
        Dead = 4
    }
}
