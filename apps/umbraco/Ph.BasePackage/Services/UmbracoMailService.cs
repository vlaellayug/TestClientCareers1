using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Email;
using System.Net.Mail;
using Umbraco.Cms.Core.Mail;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// A service for sending out emails using Umbraco's underlying mail service.
    /// </summary>
    /// <remarks>
    /// As of now, this doesn't support a "display name" parameter when sending emails, which is annoying
    /// </remarks>
    public sealed class UmbracoMailService : MailServiceBase
    {
        private readonly ILogger<UmbracoMailService> logger;
        private readonly IEmailSender emailSender;
        /// <summary>
        /// Instantiate a new instance of the mail service with the passed in HTTP Context and Logger
        /// 
        /// view Umbracos IEmailSender - https://github.com/umbraco/Umbraco-CMS/blob/e626fca2432582f052cb13654eedd9e60ef8723f/src/Umbraco.Infrastructure/Mail/EmailSender.cs
        /// </summary>
        /// <param name="emailSender">The Umbraco email sending service</param>
        /// <param name="mailConfig">Our mail configuration options</param>
        /// <param name="logger">The logging service</param>
        public UmbracoMailService(IEmailSender emailSender, IOptions<MailConfig> mailConfig, ILogger<UmbracoMailService> logger) : base(mailConfig)
        {
            this.emailSender = emailSender ?? throw new ArgumentNullException(nameof(emailSender));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Sends a mail message from the specified mail address asynchronously
        /// </summary>
        /// <param name="from">The from address. If this is null or empty then it will send using the default email address.
        /// </param>
        /// <param name="message">The message to send</param>
        /// <param name="handleExceptions">Whether to handle exceptions. The default is based on the value in <see cref="MailConfig"/></param>
        public override async Task SendEmailAsync(MailAddress from, IEmailMessage message, bool? handleExceptions = null, CancellationToken cancellationToken = default)
        {
            handleExceptions ??= mailConfig.Value.HandleExceptionsDefault;

            if (message == null)
            {
                throw new ArgumentNullException(nameof(message), "The mail message you are sending cannot be null");
            }

            if (from.Address.InvariantEquals(mailConfig.Value.TestEmailAddress))
            {
                this.logger.LogInformation("Ignored sending email as from test example domain - {TestEmailAddress}", mailConfig.Value.TestEmailAddress);
                return;
            }

            try
            {
                // Using Umbraco's EmailMessage wrapper https://github.com/umbraco/Umbraco-CMS/blob/e626fca2432582f052cb13654eedd9e60ef8723f/src/Umbraco.Core/Models/Email/EmailMessage.cs but this doesn't implement IDisposable like MailMessage does.
                var emailMessage = message.ToUmbracoEmailMessage(from);

                cancellationToken.ThrowIfCancellationRequested();

                // emailtype enum Constants.Web.EmailTypes.UserInvite etc not sure it's used for anything if no umbraco notifications are being sent.
                await emailSender.SendAsync(emailMessage, "PhCustom");

                if (this.mailConfig.Value.LogSentMail)
                {
                    this.logger.LogInformation("Sent {message}", GenerateLogMessage(from, message));
                }
            }
            catch (SmtpException sex)
            {
                this.logger.LogError(sex, "SMTP Error Code {status} sending {message}", sex.StatusCode, GenerateLogMessage(from, message));

                if (!handleExceptions.Value)
                {
                    throw;
                }
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "Error sending {message}", GenerateLogMessage(from, message));

                if (!handleExceptions.Value)
                {
                    throw;
                }
            }
        }
    }
}