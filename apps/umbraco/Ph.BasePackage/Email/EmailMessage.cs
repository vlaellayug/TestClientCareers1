using System.Net.Mail;

namespace Ph.BasePackage.Email
{
    /// <summary>
    /// Represents a message that can be sent via email using the <see cref="Services.UmbracoMailService"/>
    /// </summary>
    public sealed class EmailMessage : EmailMessageBase
    {
        /// <summary>
        /// Instantiate an instance of email message to multiple recipients
        /// </summary>
        /// <param name="to">The mail addresses to send to</param>
        /// <param name="subject">The subject</param>
        /// <param name="body">The message body</param>
        public EmailMessage(IEnumerable<MailAddress> to, string subject, string body) : base(to, subject, body)
        {
        }

        /// <summary>
        /// Instantiate an instance of an email message to a single recipient
        /// </summary>
        /// <param name="to">The mail address the email will be sent to</param>
        /// <param name="subject">The subject</param>
        /// <param name="body">The main body content</param>
        public EmailMessage(MailAddress to, string subject, string body)
            : base([to], subject, body)
        {
        }

        /// <summary>
        /// Instantiate an instance of an email message to a single recipient
        /// </summary>
        /// <param name="to">The email address the email will be sent to</param>
        /// <param name="subject">The subject</param>
        /// <param name="body">The main body content</param>
        public EmailMessage(string to, string subject, string body)
            : base(to.Split(EmailSplitChars, StringSplitOptions.RemoveEmptyEntries).Select(m => new MailAddress(m.Trim())), subject, body)
        {
        }

        /// <summary>
        /// Instantiate an instance of an email message to a single recipient sending an EmailBuilder instance
        /// </summary>
        /// <param name="to">The email address the email will be sent to</param>
        /// <param name="subject">The subject</param>
        /// <param name="builder">The email builder to generate the message body from</param>
        public EmailMessage(string to, string subject, IEmailBuilder builder)
        : base(to.Split(EmailSplitChars, StringSplitOptions.RemoveEmptyEntries).Select(m => new MailAddress(m.Trim())), subject, builder.EmailBody)
        {
            IsHtml = true;
        }
    }
}