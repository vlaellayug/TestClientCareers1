using Asp.Versioning;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.ContentApi.Auth.Composing;
using Ph.ContentApi.Auth.Configuration;
using Ph.ContentApi.Auth.Internal;
using Ph.ContentApi.Auth.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Security;

namespace Ph.ContentApi.Auth.Controllers;

/// <summary>
/// OAuth 2.0 login page controller for member authentication.
/// Handles username/password login and external OIDC provider redirects.
/// </summary>
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("oauth2")]
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Member)]
public class OAuth2LoginController : Controller
{
    private readonly IMemberSignInManager memberSignInManager;
    private readonly IMemberManager memberManager;
    private readonly IMemberProvisioningService memberProvisioningService;
    private readonly MemberAuthSettings settings;
    private readonly IMemberAuthProviderRegistry providerRegistry;
    private readonly ILogger<OAuth2LoginController> logger;

    public OAuth2LoginController(
        IMemberSignInManager memberSignInManager,
        IMemberManager memberManager,
        IMemberProvisioningService memberProvisioningService,
        IOptions<MemberAuthSettings> settings,
        IMemberAuthProviderRegistry providerRegistry,
        ILogger<OAuth2LoginController> logger)
    {
        this.memberSignInManager = memberSignInManager;
        this.memberManager = memberManager;
        this.memberProvisioningService = memberProvisioningService;
        this.settings = settings.Value;
        this.providerRegistry = providerRegistry;
        this.logger = logger;
    }

    /// <summary>
    /// Display login page for OAuth 2.0 authorization flow.
    /// </summary>
    [HttpGet("login")]
    [AllowAnonymous]
    public IActionResult Login([FromQuery] string? returnUrl = null, [FromQuery] string? error = null)
    {
        if (!settings.Enabled || !settings.OAuth2.Enabled)
        {
            return BadRequest("OAuth 2.0 is not enabled");
        }

        if (!string.IsNullOrEmpty(returnUrl) && !IsValidReturnUrl(returnUrl))
        {
            logger.LogWarning("Invalid returnUrl for OAuth2 login: {ReturnUrl}", returnUrl);
            return BadRequest("Invalid return URL");
        }

        var providers = providerRegistry.All
            .Select(r => new LoginPageProvider(
                Key: r.SchemeName,
                DisplayName: r.DisplayName,
                LoginUrl: OAuth2Routes.LoginProvider(r.SchemeName)))
            .ToList();

        var model = new LoginPageModel
        {
            ReturnUrl = returnUrl ?? "",
            Error = error,
            Providers = providers
        };

        return View(model);
    }

    /// <summary>
    /// Handle username/password login form submission.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoginPost([FromForm] string username, [FromForm] string password, [FromForm] string? returnUrl = null)
    {
        if (!settings.Enabled || !settings.OAuth2.Enabled)
        {
            return BadRequest("OAuth 2.0 is not enabled");
        }

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return RedirectToAction(nameof(Login), new { returnUrl, error = "Username and password are required" });
        }

        Microsoft.AspNetCore.Identity.SignInResult result;
        try
        {
            result = await memberSignInManager.PasswordSignInAsync(username, password, isPersistent: true, lockoutOnFailure: true);
        }
        catch (ArgumentException ex) when (ex.ParamName == "dbPassword")
        {
            // Member exists in Umbraco's identity store but has no local
            // password hash (SSO-only). Treat as invalid credentials rather
            // than a server error. Alumni take a different path via the
            // AlumniMemberSignInManager decorator and never reach this branch.
            logger.LogWarning("Login attempt for SSO-only member {Username}", username);
            return RedirectToAction(nameof(Login), new { returnUrl, error = "Invalid username or password" });
        }

        if (!result.Succeeded)
        {
            var errorMessage = GetErrorMessage(result);
            logger.LogWarning("Login failed for {Username}: {Error}", username, errorMessage);
            return RedirectToAction(nameof(Login), new { returnUrl, error = errorMessage });
        }

        logger.LogInformation("Member {Username} logged in successfully", username);

        if (!string.IsNullOrEmpty(returnUrl) && IsValidReturnUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return Redirect(OAuth2Routes.Authorize);
    }

    /// <summary>
    /// Initiate external OIDC login. The {provider} route token is matched
    /// case-insensitively against <see cref="MemberAuthSettings.Providers"/>.
    /// </summary>
    [HttpGet("login/{provider}")]
    [AllowAnonymous]
    public IActionResult LoginExternal(string provider, [FromQuery] string? returnUrl = null)
    {
        if (!settings.Enabled || !settings.OAuth2.Enabled)
        {
            return BadRequest("OAuth 2.0 is not enabled");
        }

        if (!TryResolveProvider(provider, out var scheme))
        {
            return BadRequest($"Provider '{provider}' is not enabled");
        }

        TempData["OAuth2ReturnUrl"] = returnUrl;

        var properties = new AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(ExternalCallback), new { provider = scheme }),
            Items = { ["scheme"] = scheme }
        };

        return Challenge(properties, scheme);
    }

    /// <summary>
    /// Handle external OIDC callback. The provider token must match a
    /// configured, enabled provider in <see cref="MemberAuthSettings.Providers"/>.
    /// </summary>
    [HttpGet("callback/{provider}")]
    [AllowAnonymous]
    public async Task<IActionResult> ExternalCallback(string provider)
    {
        if (!TryResolveProvider(provider, out var scheme))
        {
            return BadRequest($"Provider '{provider}' is not enabled");
        }

        var authResult = await HttpContext.AuthenticateAsync(MemberAuthComposer.MemberExternalCookieScheme);
        if (!authResult.Succeeded || authResult.Principal == null)
        {
            logger.LogWarning("{Provider} OIDC authentication failed", scheme);
            var returnUrl = TempData["OAuth2ReturnUrl"] as string;
            return RedirectToAction(nameof(Login), new { returnUrl, error = $"{scheme} authentication failed" });
        }

        await HttpContext.SignOutAsync(MemberAuthComposer.MemberExternalCookieScheme);

        var email = authResult.Principal.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
            ?? authResult.Principal.FindFirst("email")?.Value
            ?? authResult.Principal.FindFirst("preferred_username")?.Value;

        var name = authResult.Principal.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
            ?? authResult.Principal.FindFirst("name")?.Value;

        var subject = authResult.Principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? authResult.Principal.FindFirst("sub")?.Value
            ?? authResult.Principal.FindFirst("oid")?.Value;

        var groups = authResult.Principal.FindAll("groups")
            .Concat(authResult.Principal.FindAll("roles"))
            .Select(c => c.Value)
            .ToArray();

        if (string.IsNullOrEmpty(email))
        {
            logger.LogWarning("{Provider} OIDC authentication succeeded but no email claim found", scheme);
            var returnUrl = TempData["OAuth2ReturnUrl"] as string;
            return RedirectToAction(nameof(Login), new { returnUrl, error = "Email claim is required for authentication" });
        }

        try
        {
            var oidcResult = new OidcValidationResult(
                IsValid: true,
                Email: email,
                Name: name,
                Subject: subject,
                Groups: groups);

            var member = await memberProvisioningService.FindOrCreateMemberAsync(oidcResult, scheme);

            await memberSignInManager.SignInAsync(member, isPersistent: true);

            logger.LogInformation("Member {Email} authenticated via {Provider} and signed in", email, scheme);

            var returnUrlFromTempData = TempData["OAuth2ReturnUrl"] as string;
            if (!string.IsNullOrEmpty(returnUrlFromTempData) && IsValidReturnUrl(returnUrlFromTempData))
            {
                return Redirect(returnUrlFromTempData);
            }

            return Redirect(OAuth2Routes.Authorize);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to provision member from {Provider} OIDC", scheme);
            var returnUrl = TempData["OAuth2ReturnUrl"] as string;
            return RedirectToAction(nameof(Login), new { returnUrl, error = "Failed to create or find member account" });
        }
    }

    /// <summary>
    /// Resolves a route token (any casing) to the canonical scheme key from
    /// <see cref="IMemberAuthProviderRegistry"/>. Returns false if the provider
    /// is not registered (i.e. no <c>AddXxxMemberAuth</c> extension wired it up).
    /// </summary>
    private bool TryResolveProvider(string provider, out string scheme)
    {
        scheme = string.Empty;
        if (string.IsNullOrEmpty(provider))
        {
            return false;
        }

        if (providerRegistry.TryGet(provider, out var registration))
        {
            scheme = registration.SchemeName;
            return true;
        }

        return false;
    }

    private bool IsValidReturnUrl(string returnUrl)
    {
        // Url.IsLocalUrl rejects absolute URLs and scheme-relative ones, blocking
        // open-redirect payloads like "/umbraco/...evil.com" or "//evil.com/...".
        return Url.IsLocalUrl(returnUrl)
            && returnUrl.StartsWith(OAuth2Routes.Authorize, StringComparison.OrdinalIgnoreCase);
    }

    private static string GetErrorMessage(Microsoft.AspNetCore.Identity.SignInResult result) => result switch
    {
        { IsLockedOut: true } => "Account is locked out",
        { IsNotAllowed: true } => "Account is not approved",
        { RequiresTwoFactor: true } => "Two-factor authentication required",
        _ => "Invalid username or password"
    };
}

/// <summary>
/// Model for the OAuth 2.0 login page.
/// </summary>
public class LoginPageModel
{
    public string ReturnUrl { get; set; } = "";
    public string? Error { get; set; }
    public List<LoginPageProvider> Providers { get; set; } = new();
}

/// <summary>
/// External provider entry rendered on the login page.
/// </summary>
public record LoginPageProvider(string Key, string DisplayName, string LoginUrl);
