using System.Net.Mail;
using MimeKit;

namespace Ph.BasePackage.Email
{
    public static class MailExtensions
    {
        /// <summary>
        /// Converts a mail address to a MailKit MailBox address
        /// </summary>
        /// <param name="mailAddress">The original mail address</param>
        /// <returns>The new mail kit address</returns>
        public static MailboxAddress ToMailBoxAddress(this MailAddress mailAddress) => new(mailAddress.DisplayName, mailAddress.Address);
    }
}
