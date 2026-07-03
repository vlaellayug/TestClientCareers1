using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;
using Ph.BasePackage.Email;
using Ph.BasePackage.Services;
using System.Globalization;
using System.Net.Mail;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;

namespace Ph.Alumni.Services;

/// <summary>
/// Production <see cref="IAlumniEmailSender"/>. Reads editor-managed subject /
/// body / sender details from the singleton <c>alumniSettings</c> content
/// node, substitutes placeholders, and dispatches via <see cref="IMailService"/>
/// (MailKit). For localhost SMTP (Papercut) the underlying service skips TLS
/// and auth automatically.
///
/// If the content node is missing (fresh install, content not yet created),
/// the service falls back to the values in <see cref="AlumniAuthSettings"/> so
/// the auth flow still works during bootstrap.
///
/// Placeholders in editor copy use snake_case: <c>{{first_name}}</c>,
/// <c>{{last_name}}</c>, <c>{{email}}</c>, <c>{{last_position}}</c>,
/// <c>{{reason}}</c>, <c>{{submitted_at}}</c>, <c>{{review_url}}</c>,
/// <c>{{activation_url}}</c>, <c>{{expires_at}}</c>.
/// </summary>
public sealed class AlumniEmailService : IAlumniEmailSender
{
    private const string SettingsDocTypeAlias = "alumniSettings";
    private const string ActivationPageDocTypeAlias = "alumniActivationPage";
    private const string PasswordResetPageDocTypeAlias = "alumniPasswordResetPage";
    private const string BackOfficeAccessRequestsPath = "/umbraco#/alumni/alumniAccessRequests/list";
    private const string AdminNotificationCulture = "en-US";

    private readonly IUmbracoContextFactory contextFactory;
    private readonly IPublishedUrlProvider urlProvider;
    private readonly IMailService mailService;
    private readonly IOptions<AlumniAuthSettings> authSettings;
    private readonly IHttpContextAccessor httpContextAccessor;
    private readonly IClock clock;
    private readonly ILogger<AlumniEmailService> logger;

    public AlumniEmailService(
        IUmbracoContextFactory contextFactory,
        IPublishedUrlProvider urlProvider,
        IMailService mailService,
        IOptions<AlumniAuthSettings> authSettings,
        IHttpContextAccessor httpContextAccessor,
        IClock clock,
        ILogger<AlumniEmailService> logger)
    {
        this.contextFactory = contextFactory;
        this.urlProvider = urlProvider;
        this.mailService = mailService;
        this.authSettings = authSettings;
        this.httpContextAccessor = httpContextAccessor;
        this.clock = clock;
        this.logger = logger;
    }

    public async Task SendAccessRequestSubmittedAsync(AlumniRecord request, CancellationToken ct = default)
    {
        // Admin notifications are always rendered in en-US. Admins read
        // every submission in one place and shouldn't be flipping between
        // languages depending on how each alumni signed up. The submitter's
        // own data (name, email, position, reason) still flows through
        // verbatim via the placeholder tokens.
        var content = LoadContent(AdminNotificationCulture);
        var recipients = ResolveAdminRecipients(content);
        if (recipients.Length == 0)
        {
            logger.LogInformation(
                "[AlumniEmail] No admin recipients configured. Access request from {Email} not notified.",
                request.Email);
            return;
        }

        var tokens = BuildTokens(request, activationUrl: null, resetUrl: null, reviewUrl: ResolveReviewUrl(), expiresAt: null);
        var subject = Substitute(content?.AdminSubject ?? "New alumni access request", tokens);
        var body = Substitute(content?.AdminBody ?? DefaultAdminBody(), tokens);

        var to = string.Join(",", recipients);
        var message = new EmailMessage(to, subject, body) { IsHtml = true };

        await mailService.SendEmailAsync(
            ResolveFrom(content),
            message,
            handleExceptions: false,
            ct);
    }

    public Task SendActivationEmailAsync(AlumniRecord alumni, string activationToken, CancellationToken ct = default)
        => SendTokenLinkEmailAsync(
            alumni,
            activationToken,
            ActivationPageDocTypeAlias,
            authSettings.Value.ActivationTokenLifetime,
            (content, url) => (
                Subject: content?.ActivationSubject ?? "Activate your alumni account",
                Body: content?.ActivationBody ?? DefaultActivationBody(),
                ActivationUrl: url,
                ResetUrl: null),
            ct);

    public Task SendPasswordResetEmailAsync(AlumniRecord alumni, string resetToken, CancellationToken ct = default)
        => SendTokenLinkEmailAsync(
            alumni,
            resetToken,
            PasswordResetPageDocTypeAlias,
            authSettings.Value.PasswordResetTokenLifetime,
            (content, url) => (
                Subject: content?.PasswordResetSubject ?? "Reset your alumni password",
                Body: content?.PasswordResetBody ?? DefaultPasswordResetBody(),
                ActivationUrl: null,
                ResetUrl: url),
            ct);

    /// <summary>
    /// Shared "render templated copy with a tokenised action URL and send"
    /// path used by activation and password-reset. Resolves the landing
    /// page in the alumni's preferred culture and throws
    /// <see cref="InvalidOperationException"/> when the page cannot be
    /// resolved, on the principle that a dead-link email is worse than
    /// an admin-visible failure.
    /// </summary>
    private async Task SendTokenLinkEmailAsync(
        AlumniRecord alumni,
        string token,
        string landingPageDocTypeAlias,
        TimeSpan tokenLifetime,
        Func<AlumniEmailContent?, string, (string Subject, string Body, string? ActivationUrl, string? ResetUrl)> resolveCopy,
        CancellationToken ct)
    {
        var culture = NormaliseCulture(alumni.PreferredCulture);
        var content = LoadContent(culture);
        var baseUrl = ResolveLandingPageBaseUrlOrThrow(landingPageDocTypeAlias, culture);
        var actionUrl = ComposeActionUrl(baseUrl, alumni.Email, token);
        var expiresAt = clock.UtcNow + tokenLifetime;

        var copy = resolveCopy(content, actionUrl);
        var placeholders = BuildTokens(alumni, copy.ActivationUrl, copy.ResetUrl, reviewUrl: null, expiresAt: expiresAt);

        var message = new EmailMessage(alumni.Email, Substitute(copy.Subject, placeholders), Substitute(copy.Body, placeholders))
        {
            IsHtml = true,
        };

        await mailService.SendEmailAsync(
            ResolveFrom(content),
            message,
            handleExceptions: false,
            ct);
    }

    private AlumniEmailContent? LoadContent(string? culture)
    {
        try
        {
            using var ctxRef = contextFactory.EnsureUmbracoContext();
            var settingsNode = ctxRef.UmbracoContext.Content?
                .GetAtRoot()
                .SelectMany(root => root.DescendantsOrSelf())
                .FirstOrDefault(n => n.ContentType.Alias.Equals(SettingsDocTypeAlias, StringComparison.OrdinalIgnoreCase));

            return settingsNode is null ? null : new AlumniEmailContent(settingsNode, culture);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "[AlumniEmail] Could not resolve alumniSettings node; using defaults.");
            return null;
        }
    }

    private static string? NormaliseCulture(string? culture)
        => string.IsNullOrWhiteSpace(culture) ? null : culture.Trim();

    private static string[] ResolveAdminRecipients(AlumniEmailContent? content)
        => content?.AdminRecipients ?? Array.Empty<string>();

    private MailAddress ResolveFrom(AlumniEmailContent? content)
    {
        var address = !string.IsNullOrWhiteSpace(content?.SenderEmail)
            ? content!.SenderEmail
            : "no-reply@happydance.love";
        var displayName = !string.IsNullOrWhiteSpace(content?.SenderName)
            ? content!.SenderName
            : "Happydance Alumni";
        return new MailAddress(address, displayName);
    }

    private string? ResolveReviewUrl()
    {
        var req = httpContextAccessor.HttpContext?.Request;
        if (req is null)
        {
            return null;
        }
        return $"{req.Scheme}://{req.Host.Value}{BackOfficeAccessRequestsPath}";
    }

    /// <summary>
    /// Looks up the published content node with the supplied doctype
    /// alias and returns its absolute URL in the requested culture.
    /// Throws <see cref="InvalidOperationException"/> if the node hasn't
    /// been authored, isn't published in that culture, or otherwise
    /// can't be resolved to a real URL. Email recipients receiving a
    /// link to "#" is worse than a server-side error: the editor sees a
    /// stuck approval and can fix it, the alumni would just see a dead
    /// link.
    /// </summary>
    private string ResolveLandingPageBaseUrlOrThrow(string doctypeAlias, string? culture)
    {
        using var ctxRef = contextFactory.EnsureUmbracoContext();
        var page = ctxRef.UmbracoContext.Content?
            .GetAtRoot()
            .SelectMany(root => root.DescendantsOrSelf())
            .FirstOrDefault(n => n.ContentType.Alias.Equals(doctypeAlias, StringComparison.OrdinalIgnoreCase));

        if (page is null)
        {
            throw new InvalidOperationException(
                $"No published content node with doctype '{doctypeAlias}' was found. " +
                $"Create the '{doctypeAlias}' page under Home and publish it before triggering this email.");
        }

        var url = urlProvider.GetUrl(page, UrlMode.Absolute, culture);
        if (string.IsNullOrWhiteSpace(url) || url == "#")
        {
            throw new InvalidOperationException(
                $"The '{doctypeAlias}' node (key {page.Key}) couldn't resolve to a URL in culture " +
                $"'{culture ?? "(default)"}'. Make sure it's published in that culture and that the site has a hostname configured.");
        }

        return url;
    }

    internal static string ComposeActionUrl(string baseUrl, string email, string token)
    {
        var separator = baseUrl.Contains('?') ? '&' : '?';
        return $"{baseUrl}{separator}email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
    }

    internal static Dictionary<string, string> BuildTokens(AlumniRecord r, string? activationUrl, string? resetUrl, string? reviewUrl, DateTime? expiresAt)
        => new(StringComparer.OrdinalIgnoreCase)
        {
            ["first_name"] = r.FirstName ?? string.Empty,
            ["last_name"] = r.LastName ?? string.Empty,
            ["email"] = r.Email ?? string.Empty,
            ["last_position"] = r.LastPosition ?? string.Empty,
            ["reason"] = r.Reason ?? string.Empty,
            ["submitted_at"] = FormatTimestamp(r.CreatedAt),
            ["activation_url"] = activationUrl ?? string.Empty,
            ["reset_url"] = resetUrl ?? string.Empty,
            ["review_url"] = reviewUrl ?? string.Empty,
            ["expires_at"] = expiresAt.HasValue ? FormatTimestamp(expiresAt.Value) : string.Empty,
        };

    private static string FormatTimestamp(DateTime value)
        => value == default
            ? string.Empty
            : value.ToString("MMM d, yyyy h:mm tt 'UTC'", CultureInfo.InvariantCulture);

    internal static string Substitute(string template, Dictionary<string, string> tokens)
    {
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }
        foreach (var (key, value) in tokens)
        {
            template = template.Replace("{{" + key + "}}", value, StringComparison.OrdinalIgnoreCase);
        }
        return template;
    }

    internal static string DefaultAdminBody()
        => "<p>A new alumni access request has been submitted.</p>" +
           "<p><strong>{{first_name}} {{last_name}}</strong> ({{email}})<br/>" +
           "Last position: {{last_position}}<br/>" +
           "Submitted: {{submitted_at}}</p>" +
           "<p>Reason:<br/>{{reason}}</p>" +
           "<p>Review: <a href=\"{{review_url}}\">{{review_url}}</a></p>";

    internal static string DefaultActivationBody()
        => "<p>Hi {{first_name}},</p>" +
           "<p>Your alumni access has been approved. " +
           "Click the link below to set your password and activate your account. " +
           "The link expires {{expires_at}}.</p>" +
           "<p><a href=\"{{activation_url}}\">{{activation_url}}</a></p>";

    internal static string DefaultPasswordResetBody()
        => "<p>Hi {{first_name}},</p>" +
           "<p>We received a request to reset the password on your alumni account. " +
           "Click the link below to choose a new password. The link expires {{expires_at}}.</p>" +
           "<p><a href=\"{{reset_url}}\">{{reset_url}}</a></p>" +
           "<p>If you didn't request this, you can ignore this email and your password will stay the same.</p>";

    /// <summary>
    /// Minimal read-only wrapper around the published <c>alumniSettings</c>
    /// node. Kept private to this service so Ph.Alumni doesn't need a project
    /// reference to Ph.Modules (where the public typed model lives).
    /// </summary>
    private sealed class AlumniEmailContent
    {
        public AlumniEmailContent(IPublishedContent node, string? culture)
        {
            SenderName = node.Value<string>("senderName") ?? string.Empty;
            SenderEmail = node.Value<string>("senderEmail") ?? string.Empty;
            AdminRecipients = (node.Value<string>("adminNotificationRecipients") ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            AdminSubject = node.Value<string>("adminNotificationSubject", culture: culture, fallback: Fallback.ToLanguage) ?? string.Empty;
            AdminBody = node.Value<string>("adminNotificationBody", culture: culture, fallback: Fallback.ToLanguage) ?? string.Empty;

            ActivationSubject = node.Value<string>("activationSubject", culture: culture, fallback: Fallback.ToLanguage) ?? string.Empty;
            ActivationBody = node.Value<string>("activationBody", culture: culture, fallback: Fallback.ToLanguage) ?? string.Empty;

            PasswordResetSubject = node.Value<string>("passwordResetSubject", culture: culture, fallback: Fallback.ToLanguage) ?? string.Empty;
            PasswordResetBody = node.Value<string>("passwordResetBody", culture: culture, fallback: Fallback.ToLanguage) ?? string.Empty;
        }

        public string SenderName { get; }
        public string SenderEmail { get; }
        public string[] AdminRecipients { get; }
        public string AdminSubject { get; }
        public string AdminBody { get; }
        public string ActivationSubject { get; }
        public string ActivationBody { get; }
        public string PasswordResetSubject { get; }
        public string PasswordResetBody { get; }
    }
}
