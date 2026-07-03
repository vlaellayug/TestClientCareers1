using Microsoft.AspNetCore.Authorization;
using OpenIddict.Validation.AspNetCore;

namespace Ph.Alumni.Auth;

/// <summary>
/// Marks an action as accessible only to authenticated alumni. Combines the
/// <see cref="OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme"/>
/// auth scheme (so the bearer token issued by <c>AlumniTokenController</c> is
/// validated) with the <see cref="PolicyName"/> authorization policy (so the
/// principal must additionally carry the <c>IsAlumni</c> claim set to
/// <c>"true"</c>). A real Umbraco member's bearer token won't pass — they
/// have a valid principal, but no IsAlumni claim.
/// </summary>
public sealed class AlumniAccessAttribute : AuthorizeAttribute
{
    public const string PolicyName = "AlumniOnly";

    public AlumniAccessAttribute()
    {
        AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
        Policy = PolicyName;
    }
}
