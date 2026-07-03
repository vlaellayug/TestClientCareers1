using System.Net.Mail;
using MimeKit;
using UmbracoEmailMessage = Umbraco.Cms.Core.Models.Email.EmailMessage;

namespace Ph.BasePackage.Email
{
    /// <summary>
    /// Represents the implementation of a message that can be sent via email using the <see cref="Services.IMailService"/>
    /// </summary>
    public interface IEmailMessage
    {
        /// <summary>
        /// Converts this instance into a MailMessage that can be sent via the standard SMTP service
        /// </summary>
        /// <param name="from">The from address</param>
        /// <returns>A MailMessage instance</returns>
        MailMessage ToMailMessage(MailAddress from);

        /// <summary>
        /// Converts this instance into a MailMessage that can be sent via the standard SMTP service
        /// </summary>
        /// <param name="from">The from address</param>
        /// <returns>A MailMessage instance</returns>
        MailMessage ToMailMessage(string from);

        /// <summary>
        /// Converts message via MailMessage to correct form for IEmailSender in Umbraco
        /// </summary>
        /// <param name="from">The from address</param>
        /// <returns>An Umbraco email message</returns>
        UmbracoEmailMessage ToUmbracoEmailMessage(MailAddress from);

        /// <summary>
        /// Converts to a MailKit message
        /// </summary>
        /// <param name="from">The from address</param>
        /// <returns>A MailKit mime message</returns>
        MimeMessage ToMailKitMessage(MailAddress from);
    }
}