using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Ph.ContentApi.Auth.Controllers;

/// <summary>
/// OIDC userinfo endpoint (OpenID Connect Core 1.0 §5.3). Returns standard
/// profile claims for the authenticated bearer token. Additive endpoint --
/// the frontend's better-auth migration reads claims from the id_token
/// rather than calling this, but it is exposed for standards conformance
/// and any future clients that follow the OIDC discovery document.
/// </summary>
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("oauth2")]
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Member)]
public sealed class UserinfoController : ApiControllerBase
{
    public UserinfoController(IHttpContextAccessor httpContextAccessor) : base(httpContextAccessor) { }

    [HttpGet("userinfo")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    [Produces("application/json")]
    public IActionResult Userinfo()
    {
        var sub = User.FindFirst(Claims.Subject)?.Value;
        if (string.IsNullOrEmpty(sub))
        {
            return Unauthorized();
        }

        var name = User.FindFirst(Claims.Name)?.Value;
        var email = User.FindFirst(Claims.Email)?.Value;
        var roles = User.FindAll(Claims.Role).Select(c => c.Value).ToArray();

        return Ok(new
        {
            sub,
            name,
            email,
            role = roles,
        });
    }
}
