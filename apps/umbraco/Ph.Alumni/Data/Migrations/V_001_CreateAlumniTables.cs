using NPoco;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Ph.Alumni.Data.Migrations;

/// <summary>
/// Initial schema for the alumni feature. Creates three tables in their final
/// V1 shape: <c>hdAlumni</c> (one row per alumni — identity, profile,
/// lifecycle, preferred culture), <c>hdAlumniTag</c> (join to alumniTag
/// content nodes), and <c>hdAlumniHistoricalTeam</c> (join to the existing
/// site <c>team</c> content nodes). Tag/team keys are soft
/// <c>uniqueidentifier</c> references to Umbraco content nodes; orphans
/// are filtered out at resolve time.
/// Gating uses Umbraco's native Member Groups via the auto-seeded "Alumni
/// Members" umbrella, so no per-alumni group table is needed for V1.
/// </summary>
public sealed class V_001_CreateAlumniTables : MigrationBase
{
    public V_001_CreateAlumniTables(IMigrationContext context) : base(context) { }

    protected override void Migrate()
    {
        if (!TableExists("hdAlumni"))
        {
            Create.Table<AlumniSchema>().Do();

            Create.Index("IX_hdAlumni_Status")
                .OnTable("hdAlumni")
                .OnColumn("Status")
                .Ascending()
                .WithOptions().NonClustered()
                .Do();
        }

        if (!TableExists("hdAlumniTag"))
        {
            Create.Table<AlumniTagSchema>().Do();

            Create.Index("IX_hdAlumniTag_AlumniId")
                .OnTable("hdAlumniTag")
                .OnColumn("AlumniId")
                .Ascending()
                .WithOptions().NonClustered()
                .Do();

            Create.Index("IX_hdAlumniTag_TagKey")
                .OnTable("hdAlumniTag")
                .OnColumn("TagKey")
                .Ascending()
                .WithOptions().NonClustered()
                .Do();
        }

        if (!TableExists("hdAlumniHistoricalTeam"))
        {
            Create.Table<AlumniHistoricalTeamSchema>().Do();

            Create.Index("IX_hdAlumniHistoricalTeam_AlumniId")
                .OnTable("hdAlumniHistoricalTeam")
                .OnColumn("AlumniId")
                .Ascending()
                .WithOptions().NonClustered()
                .Do();

            Create.Index("IX_hdAlumniHistoricalTeam_TeamKey")
                .OnTable("hdAlumniHistoricalTeam")
                .OnColumn("TeamKey")
                .Ascending()
                .WithOptions().NonClustered()
                .Do();
        }
    }

    [TableName("hdAlumni")]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    internal sealed class AlumniSchema
    {
        [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)]
        [Column("Id")]
        public int Id { get; set; }

        [Column("Key")]
        [Index(IndexTypes.UniqueNonClustered, Name = "IX_hdAlumni_Key_Unique")]
        [NullSetting(NullSetting = NullSettings.NotNull)]
        public Guid Key { get; set; }

        [Column("Email")]
        [Length(256)]
        [Index(IndexTypes.UniqueNonClustered, Name = "IX_hdAlumni_Email_Unique")]
        public string Email { get; set; } = string.Empty;

        [Column("PasswordHash")]
        [Length(512)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? PasswordHash { get; set; }

        [Column("FirstName")]
        [Length(128)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? FirstName { get; set; }

        [Column("LastName")]
        [Length(128)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? LastName { get; set; }

        [Column("LastPosition")]
        [Length(256)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? LastPosition { get; set; }

        [Column("Location")]
        [Length(256)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Location { get; set; }

        [Column("Biography")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Biography { get; set; }

        [Column("VideoUrl")]
        [Length(1000)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? VideoUrl { get; set; }

        [Column("LinkUrl")]
        [Length(1000)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? LinkUrl { get; set; }

        [Column("Department")]
        [Length(256)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Department { get; set; }

        [Column("LastEmployedDate")]
        [Length(64)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? LastEmployedDate { get; set; }

        /// <summary>BCP-47 culture captured from Accept-Language at submit time (e.g. "en-US", "pt", "es").</summary>
        [Column("PreferredCulture")]
        [Length(16)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? PreferredCulture { get; set; }

        /// <summary>Free-text reason from the access request form. Cleared after approval.</summary>
        [Column("Reason")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Reason { get; set; }

        /// <summary>Lifecycle state. See <see cref="AlumniStatus"/>.</summary>
        [Column("Status")]
        [Constraint(Default = "0")]
        public byte Status { get; set; }

        [Column("FailedAttempts")]
        [Constraint(Default = "0")]
        public int FailedAttempts { get; set; }

        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; }

        [Column("UpdatedAt")]
        public DateTime UpdatedAt { get; set; }

        [Column("ApprovedAt")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? ApprovedAt { get; set; }

        [Column("ApprovedByUserId")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public int? ApprovedByUserId { get; set; }

        [Column("LastLoginAt")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public DateTime? LastLoginAt { get; set; }

        // V_003 adds LastPasswordResetRequestedAt to the live schema via
        // Alter.Table. Not declared here because the AlumniSchema POCO
        // shape only fires on a fresh Create.Table in V_001.
    }

    [TableName("hdAlumniTag")]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    internal sealed class AlumniTagSchema
    {
        [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)]
        [Column("Id")]
        public int Id { get; set; }

        [Column("AlumniId")]
        [ForeignKey(typeof(AlumniSchema), Column = "Id", OnDelete = System.Data.Rule.Cascade)]
        public int AlumniId { get; set; }

        /// <summary>Umbraco content key (Guid) of the alumniTag node.</summary>
        [Column("TagKey")]
        [Index(IndexTypes.UniqueNonClustered, ForColumns = "AlumniId,TagKey", Name = "IX_hdAlumniTag_AlumniId_TagKey_Unique")]
        public Guid TagKey { get; set; }

        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; }
    }

    [TableName("hdAlumniHistoricalTeam")]
    [PrimaryKey("Id", AutoIncrement = true)]
    [ExplicitColumns]
    internal sealed class AlumniHistoricalTeamSchema
    {
        [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)]
        [Column("Id")]
        public int Id { get; set; }

        [Column("AlumniId")]
        [ForeignKey(typeof(AlumniSchema), Column = "Id", OnDelete = System.Data.Rule.Cascade)]
        public int AlumniId { get; set; }

        /// <summary>Umbraco content key (Guid) of the team node.</summary>
        [Column("TeamKey")]
        [Index(IndexTypes.UniqueNonClustered, ForColumns = "AlumniId,TeamKey", Name = "IX_hdAlumniHistoricalTeam_AlumniId_TeamKey_Unique")]
        public Guid TeamKey { get; set; }

        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; }
    }
}
