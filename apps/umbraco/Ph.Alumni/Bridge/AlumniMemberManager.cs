using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Validation.AspNetCore;
using Ph.Alumni.Data;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Net;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Security;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Ph.Alumni.Bridge;

/// <summary>
/// Replaces Umbraco's default <see cref="MemberManager"/>. For requests carrying an
/// alumni member-cookie principal, the current user and their roles are projected
/// directly from the cookie's claims — bypassing <c>IMemberUserStore</c> /
/// <c>IMemberService</c>. For everything else, behaviour is identical to the base.
/// </summary>
/// <remarks>
/// This is the seam that lets Umbraco's native Restrict Public Access enforce
/// rules against alumni stored in <c>hdAlumni</c> without writing those rows
/// into <c>cmsMember</c>.
/// </remarks>
public sealed class AlumniMemberManager : MemberManager
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAlumniDataAccess _alumniDal;

    public AlumniMemberManager(
        IIpResolver ipResolver,
        IMemberUserStore store,
        IOptions<IdentityOptions> optionsAccessor,
        IPasswordHasher<MemberIdentityUser> passwordHasher,
        IEnumerable<IUserValidator<MemberIdentityUser>> userValidators,
        IEnumerable<IPasswordValidator<MemberIdentityUser>> passwordValidators,
        IdentityErrorDescriber errors,
        IServiceProvider services,
        ILogger<UserManager<MemberIdentityUser>> logger,
        IOptionsSnapshot<MemberPasswordConfigurationSettings> passwordConfiguration,
        IPublicAccessService publicAccessService,
        IHttpContextAccessor httpContextAccessor,
        IAlumniDataAccess alumniDal)
        : base(
            ipResolver,
            store,
            optionsAccessor,
            passwordHasher,
            userValidators,
            passwordValidators,
            errors,
            services,
            logger,
            passwordConfiguration,
            publicAccessService,
            httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
        _alumniDal = alumniDal;
    }

    public override async Task<MemberIdentityUser?> FindByNameAsync(string userName)
    {
        var real = await base.FindByNameAsync(userName);
        if (real is not null) return real;

        if (string.IsNullOrWhiteSpace(userName)) return null;

        var alumni = await _alumniDal.GetByEmailAsync(userName);
        if (alumni is null) return null;

        var identity = AlumniMemberPrincipal.BuildIdentity(alumni);
        return AlumniMemberPrincipal.TryBuildMemberIdentityUser(identity);
    }

    public override Task<MemberIdentityUser?> FindByEmailAsync(string email) => FindByNameAsync(email);

    public override Task<MemberIdentityUser?> GetCurrentMemberAsync()
    {
        var alumniIdentity = ResolveAlumniIdentity();
        var alumniUser = AlumniMemberPrincipal.TryBuildMemberIdentityUser(alumniIdentity);
        if (alumniUser is not null)
        {
            return Task.FromResult<MemberIdentityUser?>(alumniUser);
        }

        return base.GetCurrentMemberAsync();
    }

    public override Task<IList<string>> GetRolesAsync(MemberIdentityUser user)
    {
        var alumniIdentity = ResolveAlumniIdentity();
        if (alumniIdentity is not null
            && string.Equals(user.MemberTypeAlias, AlumniMemberClaims.MemberTypeAlias, StringComparison.Ordinal))
        {
            return Task.FromResult(AlumniMemberPrincipal.ReadGroupAliases(alumniIdentity));
        }

        return base.GetRolesAsync(user);
    }

    /// <summary>
    /// Returns the alumni <see cref="ClaimsIdentity"/> for the current request, or
    /// <see langword="null"/> when the caller is not an alumni. The result is cached in
    /// <see cref="HttpContext.Items"/> so the DAL is hit at most once per request.
    /// </summary>
    /// <remarks>
    /// Two authentication schemes are handled:
    /// <list type="bullet">
    ///   <item>Cookie scheme — the member-cookie identity is already in the
    ///   correct shape; we just confirm it is an alumni identity.</item>
    ///   <item>Bearer scheme — the OpenIddict principal carries a <c>role</c>
    ///   claim (OIDC shorthand) equal to <see cref="AlumniMemberClaims.AlumniMembersGroupName"/>.
    ///   The <c>sub</c> claim is the alumni's <see cref="AlumniRecord.Key"/>; we
    ///   look up the record and project it into the cookie-compatible shape via
    ///   <see cref="AlumniMemberPrincipal.BuildIdentity"/>.</item>
    /// </list>
    /// </remarks>
    private ClaimsIdentity? ResolveAlumniIdentity()
    {
        var http = _httpContextAccessor.HttpContext;
        var principal = http?.User;
        if (principal is null) return null;

        if (http!.Items.TryGetValue(AlumniMemberClaims.ResolvedIdentityCacheKey, out var cached))
        {
            return cached as ClaimsIdentity;
        }

        ClaimsIdentity? resolved = null;

        // Cookie scheme: principal carries the alumni cookie identity. The
        // cookie's claims are not authoritative on their own. An alumni that
        // was disabled, locked out, or deleted after sign-in still presents
        // the same cookie until it expires. Revalidate against the DAL on
        // every request and only project a fresh identity when the row is
        // still Active.
        var memberIdentity = principal.GetMemberIdentity();
        if (AlumniMemberPrincipal.IsAlumniIdentity(memberIdentity))
        {
            var subClaim = memberIdentity!.FindFirst(Claims.Subject)?.Value;
            resolved = TryProjectActiveAlumni(subClaim);
        }
        else
        {
            // Bearer scheme: alumni tokens carry role=Alumni Members. The sub
            // claim is the alumni guid; look up the record and project it into
            // the same shape the cookie scheme emits.
            var bearerIdentity = principal.Identities.FirstOrDefault(i =>
                i.IsAuthenticated
                && i.AuthenticationType == OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme
                && CarriesAlumniRole(i));
            if (bearerIdentity is not null)
            {
                var subClaim = bearerIdentity.FindFirst(Claims.Subject)?.Value;
                resolved = TryProjectActiveAlumni(subClaim);
            }
        }

        http.Items[AlumniMemberClaims.ResolvedIdentityCacheKey] = resolved;
        return resolved;
    }

    private ClaimsIdentity? TryProjectActiveAlumni(string? subClaim)
    {
        if (!Guid.TryParse(subClaim, out var alumniKey)) return null;
        var record = _alumniDal.GetByKeyAsync(alumniKey).GetAwaiter().GetResult();
        if (record is null || record.StatusEnum != AlumniStatus.Active) return null;
        return AlumniMemberPrincipal.BuildIdentity(record);
    }

    private static bool CarriesAlumniRole(ClaimsIdentity identity) =>
        // Cookie identities use ClaimTypes.Role; bearer identities from
        // OpenIddict use the OIDC-shorthand "role". Check both so this code
        // works regardless of the inbound auth scheme.
        identity.HasClaim(ClaimTypes.Role, AlumniMemberClaims.AlumniMembersGroupName)
        || identity.HasClaim(Claims.Role, AlumniMemberClaims.AlumniMembersGroupName);
}
