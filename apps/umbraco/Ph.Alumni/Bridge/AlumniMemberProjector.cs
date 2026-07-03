using Ph.Alumni.Data;
using Umbraco.Cms.Core.Models;

namespace Ph.Alumni.Bridge;

/// <summary>
/// Projects an <see cref="AlumniRecord"/> into a synthetic <see cref="IMember"/>
/// that Umbraco's back-office picker / Public Access dialog can display.
/// </summary>
/// <remarks>
/// Alumni rows live in <c>hdAlumni</c>, not <c>cmsMember</c>. Real Umbraco
/// members continue to be served by the wrapped <see cref="Umbraco.Cms.Core.Services.IMemberService"/>;
/// this projector exists so reads (<c>GetByKey</c> / <c>GetByUsername</c> / <c>GetById</c>)
/// can return alumni in the same shape Umbraco expects.
/// </remarks>
public sealed class AlumniMemberProjector
{
    /// <summary>
    /// Project an <see cref="AlumniRecord"/> onto an <see cref="IMember"/> shape.
    /// Returns <c>null</c> if no member type is supplied (the back-office can't
    /// render a member without one).
    /// </summary>
    public IMember? Project(AlumniRecord alumni, IMemberType? memberType)
    {
        if (alumni is null) throw new ArgumentNullException(nameof(alumni));
        if (memberType is null) return null;

        var displayName = ComposeDisplayName(alumni);

        var member = new Member(
            name: displayName,
            email: alumni.Email,
            username: alumni.Email,
            contentType: memberType,
            isApproved: alumni.StatusEnum == AlumniStatus.Active);

        member.Id = ToMemberId(alumni.Id);
        member.Key = alumni.Key;
        member.CreateDate = alumni.CreatedAt;
        member.UpdateDate = alumni.UpdatedAt;
        member.IsLockedOut = alumni.StatusEnum == AlumniStatus.LockedOut;
        member.LastLoginDate = alumni.LastLoginAt ?? default;
        member.FailedPasswordAttempts = alumni.FailedAttempts;

        return member;
    }

    /// <summary>
    /// Map a <c>hdAlumni.Id</c> into the synthetic int id presented to Umbraco.
    /// We negate to live in a separate ID space from <c>cmsMember.Id</c> so a
    /// <c>GetById(42)</c> for a real member never accidentally matches alumni 42.
    /// </summary>
    public static int ToMemberId(int alumniId) => -alumniId;

    /// <summary>
    /// Reverse of <see cref="ToMemberId"/>. Returns <c>null</c> if the supplied
    /// id is not in the alumni id space.
    /// </summary>
    public static int? FromMemberId(int memberId) => memberId < 0 ? -memberId : null;

    private static string ComposeDisplayName(AlumniRecord alumni)
    {
        var first = alumni.FirstName?.Trim();
        var last = alumni.LastName?.Trim();
        if (!string.IsNullOrEmpty(first) && !string.IsNullOrEmpty(last)) return $"{first} {last}";
        if (!string.IsNullOrEmpty(first)) return first!;
        if (!string.IsNullOrEmpty(last)) return last!;
        return alumni.Email;
    }
}
