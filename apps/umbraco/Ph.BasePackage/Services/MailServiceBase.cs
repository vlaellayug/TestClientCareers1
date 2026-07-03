using System.Net.Mail;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Email;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Base service for sending out emails using the <see cref="IMailService"/>
    /// </summary>
    public abstract class MailServiceBase : IMailService
    {
        protected readonly IOptions<MailConfig> mailConfig;

        /// <summary>
        /// Instantiate a new instance of the mail service with the configuration
        /// </summary>
        /// <param name="mailConfig">The mail configuration options</param>
        public MailServiceBase(IOptions<MailConfig> mailConfig)
        {
            this.mailConfig = mailConfig ?? throw new ArgumentNullException(nameof(mailConfig));
        }

        /// <summary>
        /// Sends a mail message from the specified mail address asynchronously
        /// </summary>
        /// <param name="from">The from address. If this is null or empty then it will send using the default email address.
        /// </param>
        /// <param name="message">The message to send</param>
        /// <param name="handleExceptions">Whether to handle exceptions. The default is based on the value in <see cref="MailConfig"/></param>
        public abstract Task SendEmailAsync(MailAddress from, IEmailMessage message, bool? handleExceptions = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Sends a mail message from the specified mail address (and if that is null or empty falls back to default from email) and does it asynchronously
        /// </summary>
        /// <param name="from">The from email address. If this is null or empty then the default email address is used instead.</param>
        /// <param name="message">The message to send</param>
        /// <param name="handleExceptions">Whether to handle exceptions. The default is based on the value in <see cref="MailConfig"/></param>
        public virtual async Task SendEmailAsync(string from, IEmailMessage message, bool? handleExceptions = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(from))
            {
                await SendEmailFromDefaultAddressAsync(message, handleExceptions, cancellationToken);
            }
            else
            {
                if (from.Contains('@'))
                {
                    await SendEmailAsync(new MailAddress(from), message, handleExceptions, cancellationToken);
                }
                else
                {
                    await SendEmailFromDefaultAddressAsync(message, handleExceptions, cancellationToken);
                }
            }
        }

        /// <summary>
        /// Sends a mail message from the default email address (which is configured in <see cref="MailConfig"/> read from appSettings )
        /// </summary>
        /// <param name="message">The message to send</param>
        /// <param name="handleExceptions">Whether to handle exceptions. The default is based on the value in <see cref="MailConfig"/></param>
        public virtual async Task SendEmailFromDefaultAddressAsync(IEmailMessage message, bool? handleExceptions = null, CancellationToken cancellationToken = default)
        {
            await SendEmailAsync(new MailAddress(this.mailConfig.Value.DefaultFromEmail, this.mailConfig.Value.DefaultFromName), message, handleExceptions, cancellationToken);
        }

        /// <summary>
        /// Used to generate a message for logging
        /// </summary>
        /// <param name="from">The from email</param>
        /// <param name="message">The message to log</param>
        /// <returns>The logging string</returns>
        protected static string GenerateLogMessage(MailAddress from, IEmailMessage message)
        {
            if (from == null || message == null)
            {
                return string.Empty;
            }

            try
            {
                return string.Format("email {0} sent by {1}.", message, from.Address);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
    }
}