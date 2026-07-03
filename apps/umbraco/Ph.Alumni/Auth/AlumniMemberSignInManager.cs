using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Alumni.Bridge;
using Ph.Alumni.Data;
using Ph.ContentApi.Auth.Abstractions.Access;
using Ph.ContentApi.Contracts;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Security;

namespace Ph.Alumni.Auth;

/// <summary>
/// Member sign-in manager that routes credential validation for projected
/// alumni through <see cref="IAlumniLoginService"/>. Alumni passwords live in
/// <c>hdAlumni</c>, not <c>cmsMember</c>, so the base implementation's call
/// chain (<c>UmbracoUserManager.CheckPasswordAsync</c> →
/// <c>VerifyHashedPassword</c>) hits a null <c>dbPassword</c> and throws an
/// <see cref="ArgumentException"/>. Real Umbraco members fall through to the
/// base implementation unchanged.
/// </summary>
public sealed class AlumniMemberSignInManager : MemberSignInManager
{
    private readonly IAlumniDataAccess alumniDal;
    private readonly IAlumniLoginService alumniLogin;
    private readonly IHttpContextAccessor httpContextAccessor;
    private readonly IAuthenticatedPrincipalContextAccessor principalContextAccessor;
    private readonly ILogger<AlumniMemberSignInManager> alumniLogger;

    public AlumniMemberSignInManager(
        UserManager<MemberIdentityUser> memberManager,
        IHttpContextAccessor contextAccessor,
        IUserClaimsPrincipalFactory<MemberIdentityUser> claimsFactory,
        IOptions<IdentityOptions> optionsAccessor,
        ILogger<SignInManager<MemberIdentityUser>> logger,
        IAuthenticationSchemeProvider schemes,
        IUserConfirmation<MemberIdentityUser> confirmation,
        IMemberExternalLoginProviders memberExternalLoginProviders,
        IEventAggregator eventAggregator,
        IOptions<SecuritySettings> securitySettings,
        IRequestCache requestCache,
        IAlumniDataAccess alumniDal,
        IAlumniLoginService alumniLogin,
        IAuthenticatedPrincipalContextAccessor principalContextAccessor,
        ILogger<AlumniMemberSignInManager> alumniLogger)
        : base(
            memberManager,
            contextAccessor,
            claimsFactory,
            optionsAccessor,
            logger,
            schemes,
            confirmation,
            memberExternalLoginProviders,
            eventAggregator,
            securitySettings,
            requestCache)
    {
        this.alumniDal = alumniDal;
        this.alumniLogin = alumniLogin;
        this.httpContextAccessor = contextAccessor;
        this.principalContextAccessor = principalContextAccessor;
        this.alumniLogger = alumniLogger;
    }

    public override async Task<SignInResult> PasswordSignInAsync(string userName, string password, bool isPersistent, bool lockoutOnFailure)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return SignInResult.Failed;
        }

        var alumni = await alumniDal.GetByEmailAsync(userName);
        if (alumni is null)
        {
            return await base.PasswordSignInAsync(userName, password, isPersistent, lockoutOnFailure);
        }

        var outcome = await alumniLogin.AuthenticateAsync(userName, password);
        alumniLogger.LogInformation("[AlumniAuth] form-login outcome for {Email}: {Result}", userName, outcome.Result);

        return outcome.Result switch
        {
            AlumniLoginResult.Success when outcome.Alumni is not null
                => await SignInAlumniCookieAsync(outcome.Alumni, isPersistent),
            AlumniLoginResult.LockedOut => SignInResult.LockedOut,
            AlumniLoginResult.AccountNotActive => SignInResult.NotAllowed,
            _ => SignInResult.Failed,
        };
    }

    public override async Task<SignInResult> CheckPasswordSignInAsync(MemberIdentityUser user, string password, bool lockoutOnFailure)
    {
        if (user is null || string.IsNullOrWhiteSpace(user.UserName)) return SignInResult.Failed;

        var alumni = await alumniDal.GetByEmailAsync(user.UserName);

        // Client-to-user-type binding (allow-list). Enforced only when invoked
        // via the OAuth token endpoint (request is present). Two rules:
        //   1. Alumni users may ONLY sign in via the alumni client.
        //   2. The alumni client may ONLY issue tokens for alumni users.
        // Any future client_id defaults to "not the alumni client", so
        // adding a new client can never accidentally leak alumni tokens.
        // Same denial shape either way so callers can't probe which space
        // an email lives in.
        var clientId = httpContextAccessor.HttpContext?.GetOpenIddictServerRequest()?.ClientId;
        if (clientId is not null)
        {
            var isAlumniUser = alumni is not null;
            var isAlumniClient = clientId == ApiConstants.OAuthClients.Alumni;

            if (isAlumniUser && !isAlumniClient)
            {
                alumniLogger.LogWarning("[AlumniAuth] alumni rejected on non-alumni client {Email} (client_id={ClientId})", user.UserName, clientId);
                return SignInResult.Failed;
            }
            if (isAlumniClient && !isAlumniUser)
            {
                alumniLogger.LogWarning("[AlumniAuth] non-alumni rejected on alumni client {Email} (client_id={ClientId})", user.UserName, clientId);
                return SignInResult.Failed;
            }
        }

        if (alumni is null)
        {
            return await base.CheckPasswordSignInAsync(user, password, lockoutOnFailure);
        }

        var outcome = await alumniLogin.AuthenticateAsync(user.UserName, password);
        alumniLogger.LogInformation("[AlumniAuth] check-password outcome for {Email}: {Result}", user.UserName, outcome.Result);

        if (outcome.Result == AlumniLoginResult.Success && outcome.Alumni is not null)
        {
            // Stamp the per-request principal context so the OAuth token endpoint
            // mints the token for the alumni, not for any same-email Umbraco
            // member that IMemberService.GetByUsername would otherwise return.
            var alumniRecord = outcome.Alumni;
            var displayName = string.Join(" ", new[] { alumniRecord.FirstName, alumniRecord.LastName }
                .Where(s => !string.IsNullOrWhiteSpace(s)));
            principalContextAccessor.Current = new AuthenticatedPrincipalContext(
                Kind: PrincipalKinds.Alumni,
                Key: alumniRecord.Key,
                Username: alumniRecord.Email,
                Email: alumniRecord.Email,
                DisplayName: string.IsNullOrWhiteSpace(displayName) ? null : displayName,
                Roles: new[] { AlumniMemberClaims.AlumniMembersGroupName });
        }

        return outcome.Result switch
        {
            AlumniLoginResult.Success => SignInResult.Success,
            AlumniLoginResult.LockedOut => SignInResult.LockedOut,
            AlumniLoginResult.AccountNotActive => SignInResult.NotAllowed,
            _ => SignInResult.Failed,
        };
    }

    private async Task<SignInResult> SignInAlumniCookieAsync(AlumniRecord alumni, bool isPersistent)
    {
        var http = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("HttpContext is required to sign in an alumni.");

        var identity = AlumniMemberPrincipal.BuildIdentity(alumni);
        var principal = new ClaimsPrincipal(identity);

        await http.SignInAsync(
            IdentityConstants.ApplicationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = isPersistent });

        return SignInResult.Success;
    }
}
