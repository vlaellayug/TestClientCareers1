using Microsoft.AspNetCore.Html;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Alumni.Content;

/// <summary>
/// Settings singleton for the alumni system, backed by the
/// <c>alumniSettings</c> document type. Sits under the tenant's Site Settings
/// node and parents the <c>alumniTagFolder</c> taxonomy. Surfaces editor-managed
/// copy for the alumni system emails (admin notification on new access requests,
/// and the activation email on approval).
///
/// Sender details and admin notification fields are invariant (Variations=Nothing).
/// Activation email subject / body / CTA are culture-variant.
/// </summary>
public sealed class AlumniSettings : StandardContentModelBase
{
    public AlumniSettings(IPublishedContent content, IPublishedValueFallback publishedValueFallback)
        : base(content, publishedValueFallback)
    {
    }

    // ----- Email (invariant) -----

    /// <summary>"From" name on every outbound alumni email.</summary>
    public string SenderName => this.Value<string>("senderName") ?? string.Empty;

    /// <summary>"From" address on every outbound alumni email.</summary>
    public string SenderEmail => this.Value<string>("senderEmail") ?? string.Empty;

    // ----- Admin notification (invariant) -----

    /// <summary>
    /// Comma-separated email addresses that receive the new-access-request
    /// notification. Parse to an array via <see cref="GetAdminNotificationRecipients"/>.
    /// </summary>
    public string AdminNotificationRecipients => this.Value<string>("adminNotificationRecipients") ?? string.Empty;

    public string[] GetAdminNotificationRecipients()
        => AdminNotificationRecipients
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Subject of the admin notification email. Always en-US. Supports placeholders.</summary>
    public string AdminNotificationSubject
        => this.Value<string>("adminNotificationSubject") ?? string.Empty;

    /// <summary>Body of the admin notification email (rich text). Always en-US. Supports placeholders.</summary>
    public IHtmlContent? AdminNotificationBody
        => this.Value<IHtmlContent>("adminNotificationBody");

    // ----- Activation email (culture-variant) -----

    /// <summary>Subject of the activation email sent to the alumni on approval.</summary>
    public string ActivationSubject
        => this.Value<string>("activationSubject", fallback: Fallback.ToLanguage) ?? string.Empty;

    /// <summary>Body of the activation email (rich text). Supports placeholders.</summary>
    public IHtmlContent? ActivationBody
        => this.Value<IHtmlContent>("activationBody", fallback: Fallback.ToLanguage);

    /// <summary>Text on the activation CTA button.</summary>
    public string ActivationCtaLabel
        => this.Value<string>("activationCtaLabel", fallback: Fallback.ToLanguage) ?? "Activate my account";

    // ----- Password reset email (culture-variant) -----

    /// <summary>Subject of the password-reset email sent on a forgot-password request.</summary>
    public string PasswordResetSubject
        => this.Value<string>("passwordResetSubject", fallback: Fallback.ToLanguage) ?? string.Empty;

    /// <summary>Body of the password-reset email (rich text). Supports placeholders.</summary>
    public IHtmlContent? PasswordResetBody
        => this.Value<IHtmlContent>("passwordResetBody", fallback: Fallback.ToLanguage);
}
