using Microsoft.Extensions.Logging;
using NPoco;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.Recognitions.Database.Migrations
{
    public class _01_AddRecognitionsTable : MigrationBase
    {
        public _01_AddRecognitionsTable(IMigrationContext context) : base(context)
        {
        }

        protected override void Migrate()
        {
            Logger.LogDebug("Running migration {MigrationStep}", nameof(_01_AddRecognitionsTable));

            if (TableExists(RecognitionsConfig.RecognitionsTableName))
            {
                Logger.LogDebug("The database table {DbTable} already exists, skipping", RecognitionsConfig.RecognitionsTableName);
                return;
            }

            Create.Table<RecognitionInitialSchema>().Do();
        }

        [TableName(RecognitionsConfig.RecognitionsTableName)]
        [PrimaryKey("id", AutoIncrement = true)]
        [ExplicitColumns]
        public class RecognitionInitialSchema
        {
            [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)]
            [Column("Id")]
            public int Id { get; set; }

            [Column("CreatedDate")]
            public DateTime CreatedDate { get; set; }

            [Column("ApprovedDateUtc")]
            [NullSetting(NullSetting = NullSettings.Null)]
            public DateTime? ApprovedDateUtc { get; set; }

            [Column("UpdatedDateUtc")]
            [NullSetting(NullSetting = NullSettings.Null)]
            public DateTime? UpdatedDateUtc { get; set; }

            [Column("Name")]
            [Length(255)]
            public string Name { get; set; } = string.Empty;

            [Column("Position")]
            [Length(255)]
            public string Position { get; set; } = string.Empty;

            [Column("RecipientsName")]
            [Length(255)]
            public string RecipientsName { get; set; } = string.Empty;

            [Column("RecipientsEmail")]
            [Length(255)]
            public string RecipientsEmail { get; set; } = string.Empty;

            [Column("Pillar")]
            [Length(255)]
            public string Pillar { get; set; } = string.Empty;

            [Column("Message")]
            [Length(4000)]
            public string Message { get; set; } = string.Empty;

            [Column("Visible")]
            public bool Visible { get; set; }

            [Column("EmailSent")]
            public bool EmailSent { get; set; }
        }
    }
}
