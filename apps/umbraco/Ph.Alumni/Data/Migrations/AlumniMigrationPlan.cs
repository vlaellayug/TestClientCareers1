using Umbraco.Cms.Infrastructure.Migrations;

namespace Ph.Alumni.Data.Migrations;

public sealed class AlumniMigrationPlan : MigrationPlan
{
    public AlumniMigrationPlan() : base("hdAlumni")
    {
        From(string.Empty)
            .To<V_001_CreateAlumniTables>(nameof(V_001_CreateAlumniTables))
            .To<V_002_AddCompositeIndexes>(nameof(V_002_AddCompositeIndexes))
            .To<V_003_AddPasswordResetColumns>(nameof(V_003_AddPasswordResetColumns));
    }
}
