using Umbraco.Cms.Infrastructure.Migrations;

namespace Ph.Alumni.Data.Migrations;

/// <summary>
/// Replaces the single-column secondary indexes from V_001 with composite
/// indexes that match the actual query shapes:
/// <list type="bullet">
///   <item><c>IX_hdAlumni_Status_CreatedAt</c> on <c>(Status, CreatedAt, Id)</c>
///   covers <c>ListByStatusAsync</c>'s "WHERE Status = @0 ORDER BY CreatedAt"
///   so the pending-approval queue avoids a sort. <c>Id</c> is the trailing
///   tiebreaker for rows with identical <c>CreatedAt</c>.</item>
///   <item><c>IX_hdAlumni_Status_LastName_FirstName_Id</c> covers
///   <c>SearchDirectoryAsync</c>'s "WHERE Status = Active ORDER BY LastName,
///   FirstName, Id" so the directory browse avoids a sort over active
///   alumni even without a text filter.</item>
///   <item><c>IX_hdAlumniTag_AlumniId_CreatedAt</c> on
///   <c>(AlumniId, CreatedAt) INCLUDE (TagKey)</c> and
///   <c>IX_hdAlumniHistoricalTeam_AlumniId_CreatedAt</c> on
///   <c>(AlumniId, CreatedAt) INCLUDE (TeamKey)</c> cover
///   "WHERE AlumniId = @0 ORDER BY CreatedAt" reads on the join tables.
///   The INCLUDE column makes the index covering: a SELECT of TagKey /
///   TeamKey alongside that filter can be answered from the index pages
///   without a lookup back to the table heap.</item>
/// </list>
/// The old single-column <c>AlumniId</c> indexes on the join tables become
/// redundant once the composite above and the existing unique
/// <c>(AlumniId, KeyColumn)</c> constraint are in place — either can serve
/// an AlumniId-only filter. Same for the bare <c>Status</c> index on
/// <c>hdAlumni</c>.
/// </summary>
/// <remarks>
/// The join-table composites use <see cref="MigrationBase.Execute"/> raw SQL
/// because Umbraco's fluent index builder has no <c>INCLUDE</c> primitive
/// (which is a SQL-Server-specific covering-index feature). Production
/// runs on SQL Server; the in-memory SQLite test fixture builds its own
/// schema manually and never executes this migration, so the
/// dialect-specific syntax is safe here.
/// </remarks>
public sealed class V_002_AddCompositeIndexes : MigrationBase
{
    public V_002_AddCompositeIndexes(IMigrationContext context) : base(context) { }

    protected override void Migrate()
    {
        // hdAlumni: composite indexes first, then drop the redundant single-column ones.
        Create.Index("IX_hdAlumni_Status_CreatedAt")
            .OnTable("hdAlumni")
            .OnColumn("Status").Ascending()
            .OnColumn("CreatedAt").Ascending()
            .OnColumn("Id").Ascending()
            .WithOptions().NonClustered()
            .Do();

        Create.Index("IX_hdAlumni_Status_LastName_FirstName_Id")
            .OnTable("hdAlumni")
            .OnColumn("Status").Ascending()
            .OnColumn("LastName").Ascending()
            .OnColumn("FirstName").Ascending()
            .OnColumn("Id").Ascending()
            .WithOptions().NonClustered()
            .Do();

        Delete.Index("IX_hdAlumni_Status").OnTable("hdAlumni").Do();

        // hdAlumniTag: composite with INCLUDE so a read of TagKey ordered by
        // CreatedAt is fully covered by the index. Drop the bare AlumniId
        // index — the new composite and the existing unique
        // (AlumniId, TagKey) constraint together cover every AlumniId-only
        // filter we have today.
        Execute.Sql(
            "CREATE NONCLUSTERED INDEX IX_hdAlumniTag_AlumniId_CreatedAt " +
            "ON hdAlumniTag (AlumniId, CreatedAt) INCLUDE (TagKey)").Do();

        Delete.Index("IX_hdAlumniTag_AlumniId").OnTable("hdAlumniTag").Do();

        // hdAlumniHistoricalTeam: same shape as hdAlumniTag, with TeamKey.
        Execute.Sql(
            "CREATE NONCLUSTERED INDEX IX_hdAlumniHistoricalTeam_AlumniId_CreatedAt " +
            "ON hdAlumniHistoricalTeam (AlumniId, CreatedAt) INCLUDE (TeamKey)").Do();

        Delete.Index("IX_hdAlumniHistoricalTeam_AlumniId").OnTable("hdAlumniHistoricalTeam").Do();
    }
}
