using NPoco;
using System.Text.Json.Serialization;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.Recognitions.Models
{
    [TableName(RecognitionsConfig.RecognitionsTableName)]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    public class Recognition
    {
        [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)]
        [Column("Id")]
        public int Id { get; set; }

        [Column("CreatedDate")]
        [JsonPropertyName("createdAt")]
        public DateTime CreatedDate { get; set; }

        [Column("ApprovedDateUtc")]
        [JsonIgnore]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? ApprovedDateUtc { get; set; }

        [Column("UpdatedDateUtc")]
        [JsonIgnore]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? UpdatedDateUtc { get; set; }

        [Column("EmailSentDateUtc")]
        [JsonIgnore]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? EmailSentDate { get; set; }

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

        public bool Approved => ApprovedDateUtc.HasValue;
    }
}
