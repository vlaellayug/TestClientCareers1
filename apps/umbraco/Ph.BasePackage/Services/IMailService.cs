using Ph.BasePackage.Email;
using System.Net.Mail;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// A service for sending out emails that makes things a bit simpler to deal with. Use in conjunction with <see cref="IEmailMessage"/> to construct messages.
    /// </summary>
    public interface IMailService
    {
        /// <summary>
        /// Sends a mail message from the specified mail address asynchronously
        /// </summary>
        /// <param name="from">The from address. If this is null or empty then it will send using the default email address.
        /// </param>
        /// <param name="message">The message to send</param>
        /// <param name="handleExceptions">Whether to handle exceptions. The default is based on the value in <see cref="Configuration.MailConfig"/></param>
        Task SendEmailAsync(MailAddress from, IEmailMessage message, bool? handleExceptions = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Sends a mail message from the specified mail address (and if that is null or empty falls back to default from email) and does it asynchronously
        /// </summary>
        /// <param name="from">The from email address. If this is null or empty then the default email address is used instead.</param>
        /// <param name="message">The message to send</param>
        /// <param name="handleExceptions">Whether to handle exceptions. The default is based on the value in <see cref="Configuration.MailConfig"/></param>
        Task SendEmailAsync(string from, IEmailMessage message, bool? handleExceptions = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Sends a mail message from the default email address (which is "info@currentdomain.com") asynchronously
        /// </summary>
        /// <param name="message">The message to send</param>
        /// <param name="handleExceptions">Whether to handle exceptions. The default is based on the value in <see cref="Configuration.MailConfig"/></param>
        Task SendEmailFromDefaultAddressAsync(IEmailMessage message, bool? handleExceptions = null, CancellationToken cancellationToken = default);
    }
}