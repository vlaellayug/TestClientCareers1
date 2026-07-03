using Microsoft.AspNetCore.Http;
using MimeKit;
using System.Collections.Specialized;
using System.Net.Mail;
using UmbracoEmailMessage = Umbraco.Cms.Core.Models.Email.EmailMessage;

namespace Ph.BasePackage.Email
{
    /// <summary>
    /// Base class that represents a message that can be sent via email using the <see cref="Services.UmbracoMailService"/>
    /// </summary>
    public abstract class EmailMessageBase : IEmailMessage
    {
        protected static readonly char[] EmailSplitChars = [',', ';'];

        /// <summary>
        /// Instantiate a new instance of an email message to multiple recipients
        /// </summary>
        /// <param name="to">The addresses the email will be sent to</param>
        /// <param name="subject">The subject</param>
        /// <param name="body">The main body content</param>
        public EmailMessageBase(IEnumerable<MailAddress> to, string subject, string body)
        {
            if (to == null || !to.Any())
            {
                throw new ArgumentNullException(nameof(to), "You must supply at least one valid mail address to send to");
            };

            if (string.IsNullOrEmpty(subject))
            {
                throw new ArgumentNullException(nameof(subject), "The email subject cannot be null or empty");
            };

            if (string.IsNullOrEmpty(body))
            {
                throw new ArgumentNullException(nameof(body), "The email body cannot be null or empty");
            };

            To.AddRange(to);
            Subject = subject;
            Body = body;
        }

        /// <summary>
        /// Get or set the mail addresses the email is sent to
        /// </summary>
        public virtual List<MailAddress> To { get; } = [];

        /// <summary>
        /// Get or set any attachments that will be added to the email
        /// </summary>
        public virtual List<Attachment> Attachments { get; } = [];

        /// <summary>
        /// Get or set whether the email is formatted as HTML. The default is true.
        /// </summary>
        public virtual bool IsHtml { get; set; } = true;

        /// <summary>
        /// Get or set the email address that replies are sent back to
        /// </summary>
        public virtual MailAddress? ReplyTo { get; set; }

        /// <summary>
        /// Get or set any custom headers to be added to the email
        /// </summary>
        public virtual NameValueCollection CustomHeaders { get; set; } = [];

        /// <summary>
        /// Get or set the subject line of the email
        /// </summary>
        public virtual string Subject { get; set; }

        /// <summary>
        /// Get or set the main content body of the email
        /// </summary>
        public virtual string Body { get; set; }

        /// <summary>
        /// Adds a collection of files that have been uploaded from a form HTTP POST directly to the email
        /// </summary>
        /// <param name="postedFiles">The posted files to add</param>
        public virtual void AddPostedFileAttachments(IEnumerable<IFormFile> postedFiles)
        {
            if (postedFiles != null && postedFiles.Any())
            {
                foreach (var postedFile in postedFiles)
                {
                    AddPostedFileAttachment(postedFile);
                }
            }
        }

        /// <summary>
        /// Adds a single file that have been uploaded from a form HTTP POST directly to the email
        /// </summary>
        /// <param name="postedFile">The posted file to add</param>
        public virtual void AddPostedFileAttachment(IFormFile postedFile)
        {
            if (postedFile != null && postedFile.Length > 0)
            {
                Attachments.Add(new Attachment(postedFile.OpenReadStream(), postedFile.FileName, postedFile.ContentType));
            }
        }

        /// <summary>
        /// Adds a "reply to" mail address safely (if null it's ignored)
        /// </summary>
        /// <param name="replyTo">The mail address to send replies to</param>
        public virtual void AddReplyTo(MailAddress replyTo)
        {
            if (replyTo != null)
            {
                ReplyTo = replyTo;
            }
        }

        /// <summary>
        /// Adds a "reply to" email address safely (if null or empty it's ignored)
        /// </summary>
        /// <param name="replyEmail">The email address to send replies to</param>
        public virtual void AddReplyTo(string replyEmail)
        {
            if (!string.IsNullOrEmpty(replyEmail) && replyEmail.Contains('@'))
            {
                ReplyTo = new MailAddress(replyEmail);
            }
        }

        /// <summary>
        /// Converts this instance into a MailMessage that can be sent via the standard SMTP service
        /// </summary>
        /// <param name="from">The from address</param>
        /// <returns>A MailMessage instance</returns>
        public virtual MailMessage ToMailMessage(MailAddress from)
        {
            var message = new MailMessage
            {
                IsBodyHtml = IsHtml,
                From = from ?? throw new ArgumentNullException(nameof(from), "The from address cannot be null")
            };

            foreach (var address in To)
            {
                message.To.Add(address);
            }

            if (CustomHeaders.Count > 0)
            {
                message.Headers.Add(CustomHeaders);
            }

            message.Body = Body;
            message.Subject = Subject;

            if (ReplyTo != null)
            {
                message.ReplyToList.Add(ReplyTo);
            }

            if (Attachments != null)
            {
                foreach (var attachment in Attachments.Where(x => x != null))
                {
                    message.Attachments.Add(attachment);
                }
            }

            return message;
        }

        /// <summary>
        /// Converts this instance into a MailMessage that can be sent via the standard SMTP service
        /// </summary>
        /// <param name="from">The from email</param>
        /// <returns>A MailMessage instance</returns>
        public virtual MailMessage ToMailMessage(string from)
        {
            return ToMailMessage(new MailAddress(from));
        }

        /// <summary>
        /// Converts a MailMessage into correct form for Umbraco IEmailSender EmailMessage
        /// </summary>
        /// <param name="from">The from email address<</param>
        /// <returns>An EmailMessage in Umbraco wrapped format</returns>
        public virtual UmbracoEmailMessage ToUmbracoEmailMessage(MailAddress from)
        {
            var mailMessage = ToMailMessage(from);
            var attachments = new List<Umbraco.Cms.Core.Models.Email.EmailMessageAttachment>();
            if (mailMessage.Attachments != null)
            {
                foreach (var attachment in mailMessage.Attachments)
                {
                    attachments.Add(new Umbraco.Cms.Core.Models.Email.EmailMessageAttachment(
                        attachment.ContentStream,
                        attachment.Name ?? "1"));
                }
            }

            var umbracoEmailMessage =
                new UmbracoEmailMessage(
                    mailMessage.From?.Address,
                    mailMessage.To.Select(to => to.Address).ToArray(),
                    null,
                    null,
                    mailMessage.ReplyToList.Select(replyto => replyto.Address).ToArray(),
                    mailMessage.Subject,
                    mailMessage.Body,
                    mailMessage.IsBodyHtml,
                    attachments != null && attachments.Count != 0 ? attachments : null);

            return umbracoEmailMessage;
        }

        public virtual MimeMessage ToMailKitMessage(MailAddress from)
        {
            var email = new MimeMessage();

            email.From.Add(new MailboxAddress(from.DisplayName, from.Address));
            email.To.AddRange(this.To.Select(x => x.ToMailBoxAddress()));
            email.Subject = this.Subject;

            var builder = new BodyBuilder();

            if (this.IsHtml)
            {
                builder.HtmlBody = this.Body;
            }
            else
            {
                builder.TextBody = this.Body;
            }

            if (this.Attachments != null)
            {
                foreach (var attachment in this.Attachments)
                {
                    builder.Attachments.Add(attachment.Name, attachment.ContentStream);
                }
            }

            if (this.CustomHeaders != null)
            {
                foreach (string key in this.CustomHeaders)
                {
                    var value = this.CustomHeaders[key];
                    email.Headers.Add(key, value);
                }
            }

            if (this.ReplyTo != null)
            {
                email.ReplyTo.Add(this.ReplyTo.ToMailBoxAddress());
            }

            email.Body = builder.ToMessageBody();

            return email;
        }

        /// <summary>
        /// Converts this instance into a human readable string
        /// </summary>
        /// <returns>A string containing who the email is to and the subject</returns>
        public override string ToString()
        {
            return string.Format("To: {0}, Subject: {1}", string.Join("; ", To), Subject);
        }
    }
}