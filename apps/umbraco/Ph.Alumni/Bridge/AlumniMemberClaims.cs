namespace Ph.Alumni.Bridge;

public static class AlumniMemberClaims
{
    public const string MemberTypeAlias = "hdAlumni";

    /// <summary>
    /// <see cref="Microsoft.AspNetCore.Http.HttpContext.Items"/> key used by
    /// <c>AlumniMemberManager</c> to cache the resolved alumni identity for
    /// the duration of a request, so the DAL is hit at most once per request.
    /// </summary>
    public const string ResolvedIdentityCacheKey = "hd_alumni:resolved_identity";

    /// <summary>
    /// Name of the Umbraco Member Group every signed-in alumni belongs to.
    /// In Umbraco a Member Group's <c>Name</c> doubles as the role string
    /// matched in <c>MemberRoleRuleType</c> rules, so this constant is the
    /// single source of truth for both the editor-facing display label and
    /// the role claim emitted on alumni cookies.
    /// </summary>
    public const string AlumniMembersGroupName = "Alumni Members";
}
