using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.ImageCrops.Data
{
    /// <summary>
    /// Database entity for tracking crop generation jobs
    /// </summary>
    [TableName(TableName)]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    public class CropGenerationQueueItem
    {
        public const string TableName = "CropGenerationQueue";

        /// <summary>
        /// Auto-increment primary key
        /// </summary>
        [PrimaryKeyColumn(AutoIncrement = true)]
        [Column("Id")]
        public int Id { get; set; }

        /// <summary>
        /// Umbraco media node ID
        /// </summary>
        [Column("MediaId")]
        public int MediaId { get; set; }

        /// <summary>
        /// Umbraco media GUID
        /// </summary>
        [Column("MediaKey")]
        public Guid MediaKey { get; set; }

        /// <summary>
        /// Job status: Pending, Processing, Failed
        /// </summary>
        [Column("Status")]
        [Length(20)]
        public string Status { get; set; } = "Pending";

        /// <summary>
        /// Error message if job failed
        /// </summary>
        [Column("ErrorMessage")]
        [NullSetting(NullSetting = NullSettings.Null)]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Number of retry attempts (max 2 by default)
        /// </summary>
        [Column("RetryCount")]
        public int RetryCount { get; set; }

        /// <summary>
        /// When the job was queued
        /// </summary>
        [Column("CreatedUtc")]
        public DateTime CreatedUtc { get; set; }

        /// <summary>
        /// When processing started (status changed to Processing)
        /// </summary>
        [Column("ProcessingStartedUtc")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? ProcessingStartedUtc { get; set; }

        /// <summary>
        /// When processing completed (success or failure)
        /// </summary>
        [Column("ProcessedUtc")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? ProcessedUtc { get; set; }

        /// <summary>
        /// Optional comma-separated list of crop aliases to regenerate.
        /// When null, all configured crops are regenerated (full pass, includes original WebP).
        /// When set, only crops whose alias appears in the list are regenerated (no original WebP).
        /// </summary>
        [Column("CropAliases")]
        [NullSetting(NullSetting = NullSettings.Null)]
        [Length(500)]
        public string? CropAliases { get; set; }
    }
}
