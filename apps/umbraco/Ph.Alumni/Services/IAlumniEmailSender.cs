using Ph.Alumni.Data;

namespace Ph.Alumni.Services;

/// <summary>
/// Outbound-email seam for the alumni feature. Two messages exist today —
/// admin notification when a new access request lands, and the activation
/// link sent to the alumni once an admin approves. Both are templated as
/// plain text + HTML; richer templates can be added without changing the
/// interface.
/// </summary>
public interface IAlumniEmailSender
{
    /// <summary>
    /// Notify the configured admin recipients that a new access request was
    /// submitted. No-op if no recipients are configured.
    /// </summary>
    Task SendAccessRequestSubmittedAsync(AlumniRecord request, CancellationToken ct = default);

    /// <summary>
    /// Send the alumni an activation email containing a one-time link of
    /// the shape <c>{alumniActivationPageUrl}?email=…&amp;token=…</c>. The
    /// base URL is resolved from the published <c>alumniActivationPage</c>
    /// content node in the alumni's preferred culture; throws
    /// <see cref="InvalidOperationException"/> if no such node exists or it
    /// can't be resolved to a real URL. Caller supplies the already-signed
    /// token from <see cref="Auth.IAlumniActivationTokenService"/>.
    /// </summary>
    Task SendActivationEmailAsync(AlumniRecord alumni, string activationToken, CancellationToken ct = default);

    /// <summary>
    /// Send the alumni a password-reset email containing a one-time link
    /// of the shape <c>{alumniPasswordResetPageUrl}?email=…&amp;token=…</c>.
    /// The base URL is resolved from the published
    /// <c>alumniPasswordResetPage</c> content node in the alumni's
    /// preferred culture; throws <see cref="InvalidOperationException"/>
    /// if no such node exists or it can't be resolved to a real URL.
    /// Caller supplies the already-signed token from
    /// <see cref="Auth.IAlumniPasswordResetTokenService"/>.
    /// </summary>
    Task SendPasswordResetEmailAsync(AlumniRecord alumni, string resetToken, CancellationToken ct = default);
}
