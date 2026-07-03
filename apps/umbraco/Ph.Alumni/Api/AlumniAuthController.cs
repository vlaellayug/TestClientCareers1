using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;
using Ph.Alumni.Auth;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;

namespace Ph.Alumni.Api;

/// <summary>
/// Alumni auth endpoints: activation (validate + consume), and the
/// forgot / reset / change password flows. OAuth token issuance and
/// revocation live on the unified OAuth 2.0 surface in
/// <c>Ph.ContentApi.Auth</c>.
/// </summary>
[ApiVersion(ApiConstants.Version.V1)]
[VersionedContentApiRoute("alumni/auth")]
[ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Alumni)]
public sealed class AlumniAuthController : ApiControllerBase
{
    private readonly IAlumniActivationService activation;
    private readonly IAlumniPasswordResetService passwordReset;
    private readonly ILogger<AlumniAuthController> logger;

    public AlumniAuthController(
        IHttpContextAccessor httpContextAccessor,
        IAlumniActivationService activation,
        IAlumniPasswordResetService passwordReset,
        ILogger<AlumniAuthController> logger)
        : base(httpContextAccessor)
    {
        this.activation = activation;
        this.passwordReset = passwordReset;
        this.logger = logger;
    }

    /// <summary>
    /// Inspect an activation link without consuming it. The front-end calls
    /// this on page load to decide whether to show the password form, the
    /// "expired" copy, or the "already activated" copy. POST (not GET) so
    /// the email and token never appear in URL bars, browser history,
    /// referrer headers, proxy logs, or analytics, all of which would
    /// happen for a query-string-borne secret.
    /// Always returns 200 with a JSON body, failures are not errors here,
    /// they're answers.
    /// </summary>
    [HttpPost("activate/validate")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidateActivation([FromBody] AlumniActivationValidateRequest body, CancellationToken ct)
    {
        if (body is null) return BadRequest(new { code = "INVALID_REQUEST", message = "Request body is required." });

        if (!ModelState.IsValid)
        {
            return Ok(new { valid = false, reason = "invalid" });
        }

        var outcome = await activation.ValidateAsync(body.Email, body.Token, ct);
        return outcome.Result switch
        {
            AlumniActivationResult.Success => Ok(new { valid = true, expiresAt = outcome.ExpiresAtUtc }),
            AlumniActivationResult.TokenExpired => Ok(new { valid = false, reason = "expired" }),
            AlumniActivationResult.AlreadyActivated => Ok(new { valid = false, reason = "already_activated" }),
            AlumniActivationResult.AccountDisabled => Ok(new { valid = false, reason = "account_disabled" }),
            _ => Ok(new { valid = false, reason = "invalid" }),
        };
    }

    /// <summary>
    /// Consume the one-time activation link sent in the approval email. On
    /// success, the alumni's password hash is stored and <c>Status</c> flips
    /// to <c>Active</c> so the next login works.
    /// </summary>
    [HttpPost("activate")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Activate([FromBody] AlumniActivationRequest body, CancellationToken ct)
    {
        if (body is null) return BadRequest(new { code = "INVALID_REQUEST", message = "Request body is required." });

        if (!ModelState.IsValid)
        {
            return BadRequest(new { code = "INVALID_REQUEST", errors = ModelState });
        }

        var outcome = await activation.ActivateAsync(body.Email, body.Token, body.NewPassword, ct);
        return outcome.Result switch
        {
            AlumniActivationResult.Success => Ok(new { activated = true, email = outcome.Alumni!.Email }),
            AlumniActivationResult.AlreadyActivated => Conflict(new { code = "ALREADY_ACTIVATED", message = "This account is already active. Use the login endpoint instead." }),
            AlumniActivationResult.AccountDisabled => Conflict(new { code = "ACCOUNT_DISABLED", message = "This account has been disabled by an administrator." }),
            AlumniActivationResult.TokenExpired => BadRequest(new { code = "TOKEN_EXPIRED", message = "The activation link has expired. Request a new one from the administrator." }),
            AlumniActivationResult.PasswordTooWeak => BadRequest(new { code = "PASSWORD_TOO_WEAK", message = $"Password must be at least {AlumniActivationService.MinPasswordLength} characters." }),
            _ => BadRequest(new { code = "INVALID_TOKEN", message = "The activation link is invalid." }),
        };
    }

    /// <summary>
    /// Trigger a password-reset email for the supplied address. Returns
    /// 202 Accepted unconditionally: the response is identical whether
    /// the email was unknown, the account was in a non-resettable status,
    /// the per-row cooldown was in force, or the email was actually sent.
    /// Anti-enumeration is the entire point of the endpoint.
    /// </summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword([FromBody] AlumniForgotPasswordRequest body, CancellationToken ct)
    {
        if (body is null) return BadRequest(new { code = "INVALID_REQUEST", message = "Request body is required." });

        if (!ModelState.IsValid)
        {
            return BadRequest(new { code = "INVALID_REQUEST", errors = ModelState });
        }

        var outcome = await passwordReset.RequestResetAsync(body.Email, ct);
        if (outcome.Result == AlumniPasswordResetRequestResult.InvalidInput)
        {
            return BadRequest(new { code = "INVALID_REQUEST", message = "Email is required." });
        }

        return Accepted(new { received = true });
    }

    /// <summary>
    /// Inspect a reset link without consuming it. Mirrors the activation
    /// validate path: lets the front-end render the right state (form /
    /// expired / invalid) before the alumni types a password. POST (not
    /// GET) so the token never appears in URLs, browser history, or
    /// proxy logs.
    /// </summary>
    [HttpPost("reset-password/validate")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidateReset([FromBody] AlumniResetPasswordValidateRequest body, CancellationToken ct)
    {
        if (body is null) return BadRequest(new { code = "INVALID_REQUEST", message = "Request body is required." });

        if (!ModelState.IsValid)
        {
            return Ok(new { valid = false, reason = "invalid" });
        }

        var outcome = await passwordReset.ValidateAsync(body.Email, body.Token, ct);
        return outcome.Result switch
        {
            AlumniPasswordResetResult.Success => Ok(new { valid = true, expiresAt = outcome.ExpiresAtUtc }),
            AlumniPasswordResetResult.TokenExpired => Ok(new { valid = false, reason = "expired" }),
            AlumniPasswordResetResult.AccountNotResettable => Ok(new { valid = false, reason = "account_not_resettable" }),
            _ => Ok(new { valid = false, reason = "invalid" }),
        };
    }

    /// <summary>
    /// Consume a reset token and set a new password. On success the
    /// alumni's <c>PasswordHash</c> is updated, <c>FailedAttempts</c>
    /// reset, any <see cref="Data.AlumniStatus.LockedOut"/> flipped back
    /// to <see cref="Data.AlumniStatus.Active"/>, and any outstanding
    /// OpenIddict access + refresh tokens revoked.
    /// </summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] AlumniResetPasswordRequest body, CancellationToken ct)
    {
        if (body is null) return BadRequest(new { code = "INVALID_REQUEST", message = "Request body is required." });

        if (!ModelState.IsValid)
        {
            return BadRequest(new { code = "INVALID_REQUEST", errors = ModelState });
        }

        var outcome = await passwordReset.ResetPasswordAsync(body.Email, body.Token, body.NewPassword, ct);
        return outcome.Result switch
        {
            AlumniPasswordResetResult.Success => Ok(new { reset = true, email = outcome.Alumni!.Email }),
            AlumniPasswordResetResult.TokenExpired => BadRequest(new { code = "TOKEN_EXPIRED", message = "The reset link has expired. Request a new one." }),
            AlumniPasswordResetResult.AccountNotResettable => BadRequest(new { code = "ACCOUNT_NOT_RESETTABLE", message = "This account cannot reset its password right now." }),
            AlumniPasswordResetResult.PasswordTooWeak => BadRequest(new { code = "PASSWORD_TOO_WEAK", message = $"Password must be at least {AlumniPasswordResetService.MinPasswordLength} characters." }),
            _ => BadRequest(new { code = "INVALID_TOKEN", message = "The reset link is invalid." }),
        };
    }

    /// <summary>
    /// Authenticated change-password for a signed-in alumni. Requires the
    /// current password (defence in depth against session-hijack
    /// scenarios where the bearer token is valid but the user is not
    /// actually present at the keyboard) plus the new password. On
    /// success the OpenIddict tokens for this subject are revoked, so
    /// the caller will need to log in again with the new password.
    /// </summary>
    [HttpPost("change-password")]
    [AlumniAccess]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] AlumniChangePasswordRequest body, CancellationToken ct)
    {
        if (body is null) return BadRequest(new { code = "INVALID_REQUEST", message = "Request body is required." });

        if (!ModelState.IsValid)
        {
            return BadRequest(new { code = "INVALID_REQUEST", errors = ModelState });
        }

        var keyClaim = User.FindFirst(OpenIddictConstants.Claims.Subject)?.Value;
        if (!Guid.TryParse(keyClaim, out var alumniKey))
        {
            logger.LogWarning("[AlumniAuth] ChangePassword: authenticated principal had no parseable alumni key claim.");
            return Unauthorized();
        }

        var outcome = await passwordReset.ChangePasswordAsync(alumniKey, body.CurrentPassword, body.NewPassword, ct);
        return outcome.Result switch
        {
            AlumniPasswordChangeResult.Success => Ok(new { changed = true }),
            AlumniPasswordChangeResult.AlumniNotFound => Unauthorized(),
            AlumniPasswordChangeResult.AccountNotResettable => BadRequest(new { code = "ACCOUNT_NOT_RESETTABLE", message = "This account cannot change its password right now." }),
            AlumniPasswordChangeResult.PasswordTooWeak => BadRequest(new { code = "PASSWORD_TOO_WEAK", message = $"Password must be at least {AlumniPasswordResetService.MinPasswordLength} characters." }),
            _ => BadRequest(new { code = "INVALID_CURRENT_PASSWORD", message = "Current password is incorrect." }),
        };
    }
}

public sealed class AlumniActivationValidateRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(512)]
    public string Token { get; set; } = string.Empty;
}

public sealed class AlumniActivationRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    // 512 is generous headroom for the signed payload format
    // (base64-url(guid + ticks + email) + "." + base64-url(HMAC-SHA256)).
    // Caps the work the token validator does on oversized input.
    [Required]
    [MaxLength(512)]
    public string Token { get; set; } = string.Empty;

    // 256 is the conventional max-password cap. Prevents the password
    // hasher from doing PBKDF2 rounds over an attacker-supplied 1 MB string.
    [Required]
    [MinLength(AlumniActivationService.MinPasswordLength)]
    [MaxLength(256)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class AlumniForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;
}

public sealed class AlumniResetPasswordValidateRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(512)]
    public string Token { get; set; } = string.Empty;
}

public sealed class AlumniResetPasswordRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(512)]
    public string Token { get; set; } = string.Empty;

    [Required]
    [MinLength(AlumniPasswordResetService.MinPasswordLength)]
    [MaxLength(256)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class AlumniChangePasswordRequest
{
    [Required]
    [MaxLength(256)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(AlumniPasswordResetService.MinPasswordLength)]
    [MaxLength(256)]
    public string NewPassword { get; set; } = string.Empty;
}
