using Ph.BasePackage.Services;
using System.ComponentModel.DataAnnotations;

namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Default configuration for the <see cref="IMailService"/>
    /// </summary>
    /// <remarks>These are defaults that will be overriden by anything in appSettings.json</remarks>
    public sealed class MailConfig
    {
        /// <summary>
        /// Gets the default "from" domain if none is specified. This is used to create a default email address.
        /// </summary>
        public const string DefaultDomain = "happydance.love";

        public const string ConfigSectionName = "MailService";

        /// <summary>
        /// Gets the default from email address mail is sent from. This should match SMTP server.
        /// </summary>
        [Required]
        [EmailAddress]
        public required string DefaultFromEmail { get; set; } = $"no-reply@{DefaultDomain}";

        /// <summary>
        /// Gets the default from display name
        /// </summary>
        public required string DefaultFromName { get; set; } = "Happydance";

        /// <summary>
        /// Gets an email address that, when emails are sent from, the emails are never actually sent. For testing.
        /// </summary>
        [EmailAddress]
        public required string TestEmailAddress { get; set; } = "test@example.com";

        /// <summary>
        /// Whether to log mail that is sent in the Umbraco log
        /// </summary>
        public bool LogSentMail { get; set; } = true;

        /// <summary>
        /// The default value that is set for whether we should automatically handle mail exceptions. Either way they are logged.
        /// </summary>
        public bool HandleExceptionsDefault { get; set; } = false;
    }
}