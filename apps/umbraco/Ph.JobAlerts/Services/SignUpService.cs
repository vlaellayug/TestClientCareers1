using System.Globalization;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Email;
using Ph.BasePackage.Services;
using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Service for signing-up candidates to a new job alert subscription
    /// </summary>
    public sealed class SignUpService : ISignUpService
    {
        private const int MaxEmailLength = 254;
        private const int MaxLocalLength = 64;
        private const int MaxDomainLength = 253;
        static readonly UnicodeCategory[] BannedCategories = [
            UnicodeCategory.Control,          // includes \r \n \t \0 etc.
            UnicodeCategory.Format            // includes RTL/LTR overrides and zero-width chars
        ];

        private readonly ISubscriptionService subscriptionService;
        private readonly IEmailBuilderService emailBuilder;
        private readonly IMailService mailService;
        private readonly ILogger<SignUpService> logger;
        private readonly IOptions<JobAlertConfig> jobAlertConfig;

        public SignUpService(ISubscriptionService subscriptionService, IEmailBuilderService emailBuilder, IMailService mailService, ILogger<SignUpService> logger, IOptions<JobAlertConfig> jobAlertConfig)
        {
            this.subscriptionService = subscriptionService ?? throw new ArgumentNullException(nameof(subscriptionService));
            this.emailBuilder = emailBuilder ?? throw new ArgumentNullException(nameof(emailBuilder));
            this.mailService = mailService ?? throw new ArgumentNullException(nameof(mailService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.jobAlertConfig = jobAlertConfig ?? throw new ArgumentNullException(nameof(jobAlertConfig));
        }

        /// <summary>
        /// Creates a new pending subscription and sends a verification email
        /// </summary>
        /// <param name="form">The form data</param>
        /// <returns>A response</returns>
        public async Task<AlertResponse> CreateNewSubscription(Uri baseUrl, SubscriptionFormModel form, CancellationToken cancellationToken = default)
        {
            var email = form.Email.Trim();

            if (!IsValidEmailAddressFormat(email, out var reason))
            {
                logger.LogInformation("Job Alerts: Invalid email address format for {email} - {reason}", email, reason);
                return new AlertResponse(false, "The email address you supplied is not valid");
            }

            cancellationToken.ThrowIfCancellationRequested();

            form.Email = email;
            var subscription = await this.subscriptionService.TryCreateNewSubscriptionWithinLimitAsync(form, jobAlertConfig.Value.InvitePeriod);
            if (subscription is null)
            {
                logger.LogInformation("Job Alerts: The number of invitations being sent to {email} has exceeded the maximum number of {max} and so the subscription won't be created.", email, jobAlertConfig.Value.MaxInvitesToSend);

                return new AlertResponse(false, $"Sorry, the maximum number of subscriptions ({jobAlertConfig.Value.MaxInvitesToSend}) for this email address has been reached. You may create a new subscription after {jobAlertConfig.Value.InvitePeriod.TotalHours} hours has elapsed.");
            }

            var emailBody = emailBuilder.GenerateVerificationEmailContentFor(baseUrl, subscription);

            var message = new EmailMessage(form.Email, emailBuilder.GetVerificationSubjectLine(subscription.Culture), emailBody);

            var fromEmail = emailBuilder.GetFromEmail();
            if (fromEmail is null)
            {
                logger.LogError("Job Alerts: Fatal Error sending verification email. The from email address could not be retrieved and was null.");
                return new AlertResponse(false, "Sorry, an error occurred sending your confirmation email. Please try again later.");
            }

            try
            {
                await mailService.SendEmailAsync(fromEmail, message, handleExceptions: false, cancellationToken: cancellationToken);

                logger.LogInformation("Job Alerts: Sent confirmation email for new subscription {subscription}", subscription);

                return new AlertResponse(true, emailBuilder.GetSignUpSuccessMessage(subscription.Culture));
            }
            catch (Exception ex)
            {
                logger.LogInformation(ex, "Job Alerts: An error occurred sending the verification email for {subscription}", subscription);

                return new AlertResponse(false, "Sorry, an error occurred sending your confirmation email. Please try again later.");
            }
        }

        /// <summary>
        /// Determines if an email address is in a valid format - this doesn't check if the email address is real, just that it looks like one
        /// </summary>
        /// <param name="email">The email address</param>
        /// <param name="reason">The reason the validation passed or failed</param>
        /// <returns>True if it seems OK; otherwise false - check the reason</returns>
        public static bool IsValidEmailAddressFormat(string email, out string reason)
        {
            reason = "";

            // Null/empty & quick length cap
            if (string.IsNullOrWhiteSpace(email))
            {
                reason = "Email address was null or empty";
                return false;
            }

            if (email.Length > MaxEmailLength)
            {
                reason = "Email address was too long";
                return false;
            }

            // Block control/format chars (CRLF/header injection, zero-width, bidi overrides)
            foreach (var ch in email)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (BannedCategories.Contains(cat))
                {
                    reason = "Email address contained control/format characters";
                    return false;
                }
            }

            // Must contain single '@'
            int at = email.IndexOf('@');
            if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1)
            {
                reason = "Email address must contain a single @ with text on both sides";
                return false;
            }

            // Try .NET parser (catches a lot of invalid shapes)
            MailAddress parsed;
            try
            {
                parsed = new MailAddress(email);
            }
            catch (Exception ex)
            {
                reason = $"Invalid email syntax: {ex.Message}";
                return false;
            }

            // Extract address without display name
            var addr = parsed.Address;

            // Split local/domain and check lengths
            var split = addr.Split('@');
            var local = split[0];
            var domain = split[1];

            if (local.Length == 0 || domain.Length == 0)
            {
                reason = "Local-part or domain was empty";
                return false;
            }

            if (local.Length > MaxLocalLength)
            {
                reason = "Local-part was too long";
                return false;
            }

            if (domain.Length > MaxDomainLength)
            {
                reason = "Domain was too long";
                return false;
            }

            // Basic domain shape checks (before punycode)
            if (domain.StartsWith('.') || domain.EndsWith('.') || domain.Contains(".."))
            {
                reason = "Domain had invalid dot placement";
                return false;
            }

            if (!domain.Contains('.'))
            {
                reason = "Domain must contain a dot";
                return false;
            }

            // Convert domain to punycode and validate labels
            string asciiDomain;
            try
            {
                var idn = new IdnMapping { UseStd3AsciiRules = true };
                // Normalize to NFC first to reduce confusable variance
                var normDomain = domain.Normalize(NormalizationForm.FormC);
                asciiDomain = idn.GetAscii(normDomain); // may throw on invalid IDN
            }
            catch
            {
                reason = "Domain contained invalid IDN characters";
                return false;
            }

            reason = "Email address seems a valid format";
            return true;
        }
    }
}
