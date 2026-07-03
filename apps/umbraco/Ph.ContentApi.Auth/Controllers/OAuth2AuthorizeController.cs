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
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Security;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Ph.ContentApi.Auth.Controllers;

/// <summary>
/// OAuth 2.0 authorization endpoint for member authentication.
/// Implements Authorization Code Flow + PKCE.
/// </summary>
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("oauth2")]
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Member)]
public class OAuth2AuthorizeController : ApiControllerBase
{
    private readonly IMemberSignInManager memberSignInManager;
    private readonly IMemberManager memberManager;
    private readonly IOAuthClientPrincipalBinder clientPrincipalBinder;
    private readonly MemberAuthSettings settings;
    private readonly ILogger<OAuth2AuthorizeController> logger;

    public OAuth2AuthorizeController(
        IHttpContextAccessor httpContextAccessor,
        IMemberSignInManager memberSignInManager,
        IMemberManager memberManager,
        IOAuthClientPrincipalBinder clientPrincipalBinder,
        IOptions<MemberAuthSettings> settings,
        ILogger<OAuth2AuthorizeController> logger)
        : base(httpContextAccessor)
    {
        this.memberSignInManager = memberSignInManager;
        this.memberManager = memberManager;
        this.clientPrincipalBinder = clientPrincipalBinder;
        this.settings = settings.Value;
        this.logger = logger;
    }

    [HttpGet("authorize")]
    [HttpPost("authorize")]
    [AllowAnonymous]
    public async Task<IActionResult> Authorize()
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

        if (string.IsNullOrEmpty(request.ClientId))
        {
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidClient,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "client_id is required"
                }!));
        }

        if (string.IsNullOrEmpty(request.RedirectUri))
        {
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidRequest,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "redirect_uri is required"
                }!));
        }

        if (!IsRedirectUriAllowed(request.RedirectUri))
        {
            logger.LogWarning("Redirect URI not whitelisted: {RedirectUri}", request.RedirectUri);
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidClient,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "redirect_uri is not whitelisted"
                }!));
        }

        var member = await memberManager.GetCurrentMemberAsync();

        if (member == null)
        {
            var returnUrl = $"{OAuth2Routes.Authorize}{Request.QueryString}";
            var loginUrl = $"{OAuth2Routes.Login}?returnUrl={Uri.EscapeDataString(returnUrl)}";

            logger.LogInformation("Member not authenticated, redirecting to login page");
            return Redirect(loginUrl);
        }

        // Client-to-principal-kind binding. The cookie principal might be a
        // native Umbraco member or a projected alumni. Each OAuth client is
        // bound to exactly one kind, so an alumni cookie hitting the member
        // client (or vice versa) must be refused here, before we mint a code.
        var principalKind = clientPrincipalBinder.ResolveKind(User);
        if (!clientPrincipalBinder.IsClientAllowed(request.ClientId, principalKind))
        {
            logger.LogWarning(
                "Refusing authorize: client {ClientId} is not bound to principal kind {Kind} (member {Email})",
                request.ClientId,
                principalKind,
                member.Email);
            return Forbid(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidClient,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "Client is not authorized for this account"
                }!));
        }

        var identity = new ClaimsIdentity(
            authenticationType: TokenValidationParameters.DefaultAuthenticationType,
            nameType: Claims.Name,
            roleType: Claims.Role);

        identity.AddClaim(Claims.Subject, member.Key.ToString(), Destinations.AccessToken);
        identity.AddClaim(Claims.Name, member.UserName ?? "", Destinations.AccessToken);
        identity.AddClaim(Claims.Email, member.Email ?? "", Destinations.AccessToken);

        identity.SetScopes(request.GetScopes());

        var principal = new ClaimsPrincipal(identity);

        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private bool IsRedirectUriAllowed(string redirectUri)
    {
        if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out _))
        {
            return false;
        }

        return settings.OAuth2.AllowedRedirectUris.Any(allowed =>
            string.Equals(allowed, redirectUri, StringComparison.OrdinalIgnoreCase));
    }
}
