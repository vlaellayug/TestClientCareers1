using System.Linq;
using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using Ph.ContentApi.Auth.Abstractions.Access;
using Ph.ContentApi.Auth.Configuration;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Security;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Ph.ContentApi.Auth.Controllers;

/// <summary>
/// OAuth 2.0 token endpoint for member authentication.
/// Handles authorization code exchange and refresh token flows.
/// </summary>
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("oauth2")]
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Member)]
public class OAuth2TokenController : ApiControllerBase
{
    private readonly IMemberManager memberManager;
    private readonly MemberSignInManager memberSignInManager;
    private readonly IMemberService memberService;
    private readonly IAuthenticatedPrincipalContextAccessor principalContextAccessor;
    private readonly MemberAuthSettings settings;
    private readonly ILogger<OAuth2TokenController> logger;

    public OAuth2TokenController(
        IHttpContextAccessor httpContextAccessor,
        IMemberManager memberManager,
        MemberSignInManager memberSignInManager,
        IMemberService memberService,
        IAuthenticatedPrincipalContextAccessor principalContextAccessor,
        IOptions<MemberAuthSettings> settings,
        ILogger<OAuth2TokenController> logger)
        : base(httpContextAccessor)
    {
        this.memberManager = memberManager;
        this.memberSignInManager = memberSignInManager;
        this.memberService = memberService;
        this.principalContextAccessor = principalContextAccessor;
        this.settings = settings.Value;
        this.logger = logger;
    }

    [HttpPost("token")]
    [AllowAnonymous]
    [Produces("application/json")]
    public async Task<IActionResult> Exchange()
    {
        if (!settings.Enabled || !settings.OAuth2.Enabled)
        {
            return BadRequest(new
            {
                error = Errors.InvalidRequest,
                error_description = "OAuth 2.0 is not enabled"
            });
        }

        var request = HttpContext.GetOpenIddictServerRequest();
        if (request == null)
        {
            return BadRequest(new
            {
                error = Errors.InvalidRequest,
                error_description = "The OpenIddict request cannot be retrieved"
            });
        }

        if (request.IsAuthorizationCodeGrantType())
        {
            return await HandleAuthorizationCodeGrant(request);
        }

        if (request.IsRefreshTokenGrantType())
        {
            return await HandleRefreshTokenGrant(request);
        }

        if (request.IsPasswordGrantType())
        {
            return await HandlePasswordGrant(request);
        }

        return Forbid(
            authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            properties: new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.UnsupportedGrantType,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "Only authorization_code, refresh_token, and password grant types are supported"
            }!));
    }

    private async Task<IActionResult> HandleAuthorizationCodeGrant(OpenIddictRequest request)
    {
        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded || result.Principal == null)
        {
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidGrant,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "Invalid or expired authorization code"
                }!));
        }

        var memberKeyString = result.Principal.FindFirst(Claims.Subject)?.Value;
        if (string.IsNullOrEmpty(memberKeyString) || !Guid.TryParse(memberKeyString, out var memberKey))
        {
            logger.LogError("Invalid subject claim in authorization code");
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidGrant,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "Invalid member identifier"
                }!));
        }

        var memberData = memberService.GetByKey(memberKey);
        if (memberData == null)
        {
            logger.LogWarning("Member {MemberKey} not found during token exchange", memberKey);
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidGrant,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "Member account not found"
                }!));
        }

        return BuildAndSignInPrincipal(memberData, result.Principal.GetScopes());
    }

    private async Task<IActionResult> HandleRefreshTokenGrant(OpenIddictRequest request)
    {
        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded || result.Principal == null)
        {
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidGrant,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "Invalid or expired refresh token"
                }!));
        }

        var memberKeyString = result.Principal.FindFirst(Claims.Subject)?.Value;
        if (string.IsNullOrEmpty(memberKeyString) || !Guid.TryParse(memberKeyString, out var memberKey))
        {
            logger.LogError("Invalid subject claim in refresh token");
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidGrant,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "Invalid member identifier"
                }!));
        }

        var memberData = memberService.GetByKey(memberKey);
        if (memberData == null)
        {
            logger.LogWarning("Member {MemberKey} not found during refresh token exchange", memberKey);
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidGrant,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "Member account not found or disabled"
                }!));
        }

        return BuildAndSignInPrincipal(memberData, result.Principal.GetScopes());
    }

    private async Task<IActionResult> HandlePasswordGrant(OpenIddictRequest request)
    {
        var username = request.Username ?? string.Empty;
        var password = request.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return DenyGrant("Username and password are required.");
        }

        var identityUser = await memberManager.FindByNameAsync(username)
            ?? await memberManager.FindByEmailAsync(username);
        if (identityUser is null)
        {
            return DenyGrant("Invalid username or password.");
        }

        Microsoft.AspNetCore.Identity.SignInResult checkResult;
        try
        {
            checkResult = await memberSignInManager.CheckPasswordSignInAsync(identityUser, password, lockoutOnFailure: true);
        }
        catch (ArgumentException ex) when (ex.ParamName == "dbPassword")
        {
            // Defensive fallback for any unusual case where a member with no
            // password hash slips past the decorator's projection. Alumni take
            // a different path through AlumniMemberSignInManager.
            logger.LogWarning("Password grant attempt for member with no local hash: {Username}", username);
            return DenyGrant("Invalid username or password.");
        }

        if (!checkResult.Succeeded)
        {
            var description = checkResult switch
            {
                { IsLockedOut: true } => "Account is locked. Try again later.",
                { IsNotAllowed: true } => "Account is not active.",
                _ => "Invalid username or password.",
            };
            return DenyGrant(description);
        }

        // Resolve the authenticated principal explicitly by Key (Guid),
        // never by username/email. Username and email collide across stores
        // (an Umbraco member and an alumni can share an email), so a
        // GetByUsername/GetByEmail lookup at this point would silently route
        // the token to the wrong identity. The credential validator that
        // succeeded stamps IAuthenticatedPrincipalContextAccessor with the
        // alumni key when applicable; otherwise the IdentityUser found at
        // the top of this method holds the native member key.
        var resolvedKey = principalContextAccessor.Current?.Key ?? identityUser.Key;
        var memberData = memberService.GetByKey(resolvedKey);
        if (memberData is null)
        {
            return DenyGrant("Member account not found.");
        }

        return BuildAndSignInPrincipal(memberData, request.GetScopes());
    }

    private IActionResult BuildAndSignInPrincipal(IMember memberData, IEnumerable<string> scopes)
    {
        var identity = new ClaimsIdentity(
            authenticationType: TokenValidationParameters.DefaultAuthenticationType,
            nameType: Claims.Name,
            roleType: Claims.Role);

        // Subject and Email travel on both tokens per OIDC convention.
        // Name (display) goes on both so the frontend can populate the chrome
        // straight from the access-token claims. We use memberData.Name
        // (the display name captured during provisioning from the OIDC
        // `name` claim, e.g. "Alice Smith") rather than the Username (which
        // is the email). When the Name was not populated, fall back to
        // Username so the access-token still carries a stable identifier.
        var displayName = !string.IsNullOrWhiteSpace(memberData.Name)
            ? memberData.Name
            : memberData.Username;

        identity.AddClaim(Claims.Subject, memberData.Key.ToString(), Destinations.AccessToken);
        identity.AddClaim(Claims.Name, displayName, Destinations.AccessToken);
        identity.AddClaim(Claims.Email, memberData.Email, Destinations.AccessToken);

        // Role claims come from IMemberService.GetAllRoles(int), which the
        // alumni decorator routes by id-space (alumni live in a negated int
        // partition, see AlumniMemberProjector). Using the int overload keeps
        // role lookup unambiguous even when an alumni and an Umbraco member
        // share a username/email. We stay alumni-agnostic here.
        foreach (var role in memberService.GetAllRoles(memberData.Id) ?? Enumerable.Empty<string>())
        {
            identity.AddClaim(Claims.Role, role, Destinations.AccessToken);
        }

        identity.SetScopes(scopes);
        identity.SetDestinations(GetDestinations);

        logger.LogInformation("Issuing tokens for member {MemberKey} ({Email})", memberData.Key, memberData.Email);

        return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private IActionResult DenyGrant(string description) =>
        Forbid(
            authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            properties: new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidGrant,
                [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description,
            }!));

    private static IEnumerable<string> GetDestinations(Claim claim)
    {
        // Every claim travels on the access token. Subject, Name, Email, and
        // Role also travel on the id_token so the frontend can identify the
        // user (alumni vs regular member, via the role claim) and populate
        // the chrome without an extra round-trip. Per OIDC convention `sub`
        // is required on the id_token; `name` and `email` are standard
        // profile claims; `role` is what enterprise IdPs (Entra, Okta) emit
        // for app-role identification.
        yield return Destinations.AccessToken;
        if (claim.Type is Claims.Subject or Claims.Name or Claims.Email or Claims.Role)
        {
            yield return Destinations.IdentityToken;
        }
    }
}
