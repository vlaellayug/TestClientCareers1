using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using OpenIddict.Validation.AspNetCore;
using Ph.ContentApi.Auth.Configuration;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;

namespace Ph.ContentApi.Auth.Services;

/// <summary>
/// Resolves the current bearer-authenticated member from the OpenIddict
/// validation scheme. Used by Content API gating to honour Restrict Public
/// Access on endpoints that don't have <c>[Authorize]</c>.
/// </summary>
internal sealed class ContentApiAuthService : IContentApiAuthService
{
    private readonly IMemberManager memberManager;
    private readonly IMemberService memberService;
    private readonly IHttpContextAccessor httpContextAccessor;
    private readonly MemberAuthSettings settings;

    public ContentApiAuthService(
        IMemberManager memberManager,
        IMemberService memberService,
        IHttpContextAccessor httpContextAccessor,
        IOptions<MemberAuthSettings> settings)
    {
        this.memberManager = memberManager;
        this.memberService = memberService;
        this.httpContextAccessor = httpContextAccessor;
        this.settings = settings.Value;
    }

    /// <inheritdoc />
    public async Task<MemberIdentityUser?> GetCurrentMemberAsync()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null || !settings.OAuth2.Enabled)
        {
            return null;
        }

        // Explicitly authenticate against the OpenIddict bearer scheme so this works
        // on endpoints that don't have [Authorize] (e.g. Content API endpoints gated by
        // [ApiAccess] + Public Access). When the request has a valid Bearer token, this
        // returns the principal; otherwise it returns NoResult.
        ClaimsPrincipal? principal = null;
        var authResult = await httpContext.AuthenticateAsync(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
        if (authResult.Succeeded && authResult.Principal is not null)
        {
            principal = authResult.Principal;
        }
        else if (httpContext.User?.Identity?.IsAuthenticated == true)
        {
            // Already authenticated via [Authorize] earlier in the pipeline.
            principal = httpContext.User;
        }

        if (principal is null)
        {
            return null;
        }

        var memberKeyString = principal.FindFirst(OpenIddict.Abstractions.OpenIddictConstants.Claims.Subject)?.Value;
        if (string.IsNullOrEmpty(memberKeyString) || !Guid.TryParse(memberKeyString, out var memberKey))
        {
            return null;
        }

        var memberData = memberService.GetByKey(memberKey);
        if (memberData is null)
        {
            return null;
        }

        return await memberManager.FindByIdAsync(memberData.Id.ToString());
    }
}
