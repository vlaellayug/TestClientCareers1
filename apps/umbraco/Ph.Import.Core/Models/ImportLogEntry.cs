using NPoco;
using Ph.BasePackage.Models;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.Import.Core.Models
{
    /// <summary>
    /// Represents the default fields for an Import Log Entry
    /// </summary>
    public abstract class ImportLogEntryBase
    {
        [PrimaryKeyColumn(AutoIncrement = true)]
        [Column("Id")]
        public int Id { get; set; }

        [Column("DateStarted")]
        public DateTime DateStarted { get; set; }

        [Column("DateFinished")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? DateFinished { get; set; }

        [Column("Success")]
        public bool Success { get; set; }

        [Column("Warnings")]
        public int Warnings { get; set; }

        [Column("Errors")]
        public int Errors { get; set; }

        [Column("UpdateCount")]
        public int UpdateCount { get; set; }

        [Column("CreatedCount")]
        public int CreatedCount { get; set; }

        [Column("DeletedCount")]
        public int DeletedCount { get; set; }

        [Column("Force")]
        public bool Force { get; set; } = false;

        [Column("User")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? User { get; set; }

        [Column("WasFullRefresh")]
        public bool WasFullRefresh { get; set; } = false;
    }

    [TableName(ImportConfig.ImportLogTableName)]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    public sealed class ImportLogEntry : ImportLogEntryBase
    {
        [Column("MessagesJson")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? MessagesJson { get; set; }

        /// <summary>
        /// Creates a new <see cref="ImportLogEntry"/> based on the data in the <see cref="ImportResponse"/>
        /// </summary>
        /// <param name="response">The response to convert</param>
        /// <returns>A log entry</returns>
        public static ImportLogEntry CreateFromResponse(ImportResponse response)
        {
            var result = response.Result;

            int errorCount = result.Messages.Count(a => a.AlertType == AlertType.Danger);

            var logEntry = new ImportLogEntry
            {
                DateStarted = result.DateStarted.ToUniversalTime(),
                DateFinished = result.DateEnded.HasValue ? result.DateEnded.Value.ToUniversalTime() : null,
                Success = !result.HasErrors && errorCount == 0 && result.DateEnded.HasValue,
                UpdateCount = result.UpdateCount,
                CreatedCount = result.CreateCount,
                DeletedCount = result.DeleteCount,
                Force = result.Force,
                User = result.User,
                MessagesJson = response.MessagesJson,
                Warnings = result.Messages.Count(a => a.AlertType == AlertType.Warning),
                Errors = errorCount,
                WasFullRefresh = result.WasFullRefresh,
            };

            return logEntry;
        }

        public override string ToString() => $"{this.DateStarted} - {this.DateFinished} Success: {Success}";
    }

    [TableName(ImportConfig.ImportLogTableName)]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    public sealed class ImportLogEntryList : ImportLogEntryBase
    {
    }
}
