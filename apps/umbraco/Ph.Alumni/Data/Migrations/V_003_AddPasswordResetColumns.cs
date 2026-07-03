using Umbraco.Cms.Infrastructure.Migrations;

namespace Ph.Alumni.Data.Migrations;

/// <summary>
/// Adds <c>LastPasswordResetRequestedAt</c> to <c>hdAlumni</c>. The column
/// backs a per-row cooldown for the forgot-password endpoint: the service
/// refuses to issue a new reset token within
/// <c>AlumniAuthSettings.PasswordResetRequestCooldown</c> of the last request.
/// Cheap, no middleware, survives restart, and keeps the 202 response shape
/// indistinguishable to the caller. Nullable so existing rows do not need a
/// backfill: a null value means "no request on record" and the first
/// forgot-password attempt is always allowed.
/// </summary>
public sealed class V_003_AddPasswordResetColumns : MigrationBase
{
    public V_003_AddPasswordResetColumns(IMigrationContext context) : base(context) { }

    protected override void Migrate()
    {
        if (TableExists("hdAlumni") && !ColumnExists("hdAlumni", "LastPasswordResetRequestedAt"))
        {
            Alter.Table("hdAlumni")
                .AddColumn("LastPasswordResetRequestedAt").AsDateTime().Nullable()
                .Do();
        }
    }
}
