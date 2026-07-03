namespace Ph.Alumni.Data;

/// <summary>
/// Lifecycle state of an alumni record. Stored as <c>byte</c> in <c>hdAlumni.Status</c>.
/// </summary>
public enum AlumniStatus : byte
{
    /// <summary>Submitted access request, awaiting admin review.</summary>
    PendingApproval = 0,

    /// <summary>Admin approved; alumni hasn't set their password yet.</summary>
    PendingActivation = 1,

    /// <summary>Approved, activated, can log in.</summary>
    Active = 2,

    /// <summary>Locked out by security (too many failed login attempts).</summary>
    LockedOut = 3,

    /// <summary>Disabled by admin action.</summary>
    Disabled = 4,
}
