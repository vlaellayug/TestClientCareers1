using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Ph.Alumni.Data;
using Umbraco.Cms.Core.Security;

namespace Ph.Alumni.Bridge;

/// <summary>
/// Pure-logic helpers for projecting an <see cref="AlumniRecord"/> into a
/// <see cref="ClaimsIdentity"/> compatible with Umbraco's member cookie scheme,
/// and for reading those claims back into a <see cref="MemberIdentityUser"/>
/// without round-tripping through <c>IMemberUserStore</c> / <c>IMemberService</c>.
/// </summary>
public static class AlumniMemberPrincipal
{
    /// <summary>
    /// Builds the <see cref="ClaimsIdentity"/> we sign an alumni into Umbraco's
    /// member cookie scheme (<see cref="IdentityConstants.ApplicationScheme"/>) with.
    /// The umbrella <see cref="AlumniMemberClaims.AlumniMembersGroupName"/> is
    /// always emitted as a role so editors can gate content for "any alumni"
    /// via the matching Umbraco Member Group; caller-supplied per-alumni
    /// groups are merged alongside it (de-duped, case-insensitive).
    /// </summary>
    public static ClaimsIdentity BuildIdentity(AlumniRecord alumni, IEnumerable<string>? additionalGroupAliases = null)
    {
        if (alumni is null) throw new ArgumentNullException(nameof(alumni));

        var identity = new ClaimsIdentity(
            authenticationType: IdentityConstants.ApplicationScheme,
            nameType: ClaimTypes.Name,
            roleType: ClaimTypes.Role);

        var memberIdString = AlumniMemberProjector.ToMemberId(alumni.Id).ToString(CultureInfo.InvariantCulture);
        var displayName = !string.IsNullOrWhiteSpace(alumni.FirstName)
            ? alumni.FirstName
            : alumni.Email;

        // NameIdentifier holds the negative member-space id so the
        // AlumniMemberServiceDecorator can route IMemberService.GetById(id)
        // back to the alumni record. The `sub` claim carries alumni.Key (a
        // guid) so cookie and bearer principals agree on `sub`.
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, memberIdString));
        identity.AddClaim(new Claim(ClaimTypes.Name, displayName));
        identity.AddClaim(new Claim(ClaimTypes.Email, alumni.Email));
        identity.AddClaim(new Claim("sub", alumni.Key.ToString()));

        var groups = new[] { AlumniMemberClaims.AlumniMembersGroupName }
            .Concat(additionalGroupAliases ?? Array.Empty<string>())
            .Where(g => !string.IsNullOrWhiteSpace(g))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var alias in groups)
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, alias));
        }

        return identity;
    }

    /// <summary>
    /// True when the supplied identity is an alumni cookie principal that we issued.
    /// Detected by the <see cref="ClaimTypes.NameIdentifier"/> falling in the
    /// alumni id-space (a negative integer decoded via
    /// <see cref="AlumniMemberProjector.FromMemberId"/>).
    /// </summary>
    public static bool IsAlumniIdentity(ClaimsIdentity? identity)
    {
        if (identity is null || !identity.IsAuthenticated) return false;
        var idClaim = identity.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(idClaim, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            && AlumniMemberProjector.FromMemberId(id) is not null;
    }

    /// <summary>
    /// Project the alumni claims back into a <see cref="MemberIdentityUser"/>
    /// instance — exactly as Umbraco's <c>MemberManager.GetCurrentMemberAsync</c>
    /// would expect to receive from <c>UserManager.GetUserAsync(principal)</c>.
    /// </summary>
    public static MemberIdentityUser? TryBuildMemberIdentityUser(ClaimsIdentity? identity)
    {
        if (!IsAlumniIdentity(identity)) return null;

        var idClaim = identity!.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var subClaim = identity.FindFirst("sub")?.Value;
        var name = identity.FindFirst(ClaimTypes.Name)?.Value;
        var email = identity.FindFirst(ClaimTypes.Email)?.Value ?? name;

        if (string.IsNullOrWhiteSpace(idClaim) || string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        // sub carries the alumni's Guid Key — the principal isn't usable
        // without it. Fail closed rather than projecting a member with
        // Key = Guid.Empty, which would silently mismatch every downstream
        // equality check that compares against alumni.Key.
        if (!Guid.TryParse(subClaim, out var key))
        {
            return null;
        }

        return new MemberIdentityUser
        {
            Id = idClaim,
            UserName = email,
            Email = email,
            Name = name,
            MemberTypeAlias = AlumniMemberClaims.MemberTypeAlias,
            IsApproved = true,
            Key = key,
        };
    }

    /// <summary>
    /// Reads alumni group aliases from the role claims of an alumni identity.
    /// </summary>
    public static IList<string> ReadGroupAliases(ClaimsIdentity? identity)
    {
        if (!IsAlumniIdentity(identity)) return Array.Empty<string>();
        return identity!.FindAll(ClaimTypes.Role)
            .Select(c => c.Value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .ToArray();
    }
}
