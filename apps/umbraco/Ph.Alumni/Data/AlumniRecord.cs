using NPoco;

namespace Ph.Alumni.Data;

[TableName("hdAlumni")]
[PrimaryKey("Id", AutoIncrement = true)]
public sealed class AlumniRecord
{
    public int Id { get; set; }
    public Guid Key { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? LastPosition { get; set; }
    public string? Location { get; set; }
    public string? Biography { get; set; }
    public string? VideoUrl { get; set; }
    public string? LinkUrl { get; set; }
    public string? Department { get; set; }
    public string? LastEmployedDate { get; set; }

    /// <summary>
    /// BCP-47 culture code captured at access-request time
    /// (e.g. "en-US", "pt", "es"). Drives the language of system emails
    /// sent to this alumni and acts as the fallback culture for profile
    /// reads when the request doesn't carry Accept-Language. The email
    /// service falls back to the site's default culture when null.
    /// </summary>
    public string? PreferredCulture { get; set; }

    /// <summary>Free-text reason from the access request form. Cleared after approval.</summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Lifecycle state, stored as <c>byte</c>. Use <see cref="StatusEnum"/> for typed access.
    /// </summary>
    public byte Status { get; set; }

    public int FailedAttempts { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// Timestamp of the most recent forgot-password request. Backs the
    /// per-row cooldown enforced by
    /// <c>AlumniAuthSettings.PasswordResetRequestCooldown</c>. Null when
    /// the alumni has never used the forgot-password flow.
    /// </summary>
    public DateTime? LastPasswordResetRequestedAt { get; set; }

    /// <summary>Typed accessor for <see cref="Status"/>. Not persisted directly.</summary>
    [Ignore]
    public AlumniStatus StatusEnum
    {
        get => (AlumniStatus)Status;
        set => Status = (byte)value;
    }
}
