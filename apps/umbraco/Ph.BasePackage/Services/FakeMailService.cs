using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Email;
using System.Net.Mail;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Fake mail service that doesn't do any actual sending (but will log to Umbraco log)
    /// </summary>
    public sealed class FakeMailService : IMailService
    {
        private readonly IOptions<MailConfig> mailConfig;
        private readonly ILogger<UmbracoMailService> logger;

        public FakeMailService(IOptions<MailConfig> configOptions, ILogger<UmbracoMailService> logger)
        {
            this.mailConfig = configOptions;
            this.logger = logger;
        }

        public MailAddress GetDefaultFromEmailAddress() => new(mailConfig.Value.DefaultFromEmail, mailConfig.Value.DefaultFromName);

        public Task SendEmailAsync(MailAddress from, IEmailMessage message, bool? handleExceptions = null, CancellationToken cancellationToken = default)
        {
            logger.LogInformation("Fake Mail service is sending {from} to {message}", from, message);

            return Task.CompletedTask;
        }

        public Task SendEmailAsync(string from, IEmailMessage message, bool? handleExceptions = null, CancellationToken cancellationToken = default)
        {
            logger.LogInformation("Fake Mail service is sending {from} to {message}", from, message);

            return Task.CompletedTask;
        }

        public Task SendEmailFromDefaultAddressAsync(IEmailMessage message, bool? handleExceptions = null, CancellationToken cancellationToken = default) 
            => SendEmailAsync(GetDefaultFromEmailAddress(), message, handleExceptions, cancellationToken);
    }
}
