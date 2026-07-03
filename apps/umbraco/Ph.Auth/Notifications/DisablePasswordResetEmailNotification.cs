using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Auth.Configuration;
using Ph.BasePackage.Email;
using Ph.BasePackage.Services;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ph.Auth.Notifications
{
    /// <summary>
    /// Registers <see cref="DisablePasswordResetEmailNotification"/>.
    /// </summary>
    public sealed class DisablePasswordResetEmailComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services
                .AddOptions<PhCreativeAuthOptions>()
                .Bind(builder.Config.GetSection(PhCreativeAuthOptions.SectionKey));

            builder.AddNotificationHandler<SendEmailNotification, DisablePasswordResetEmailNotification>();
        }
    }

    /// <summary>
    /// Suppresses the default Umbraco password-reset email for users on a Ph.Creative-managed
    /// email domain (because those users sign in via SSO) and replies with an explanatory email
    /// instead.
    /// </summary>
    internal sealed class DisablePasswordResetEmailNotification : INotificationHandler<SendEmailNotification>
    {
        private const string PasswordResetEmailType = "PasswordReset";

        private readonly ILogger<DisablePasswordResetEmailNotification> logger;
        private readonly IMailService mailService;
        private readonly IEmailBuilder emailBuilder;
        private readonly IOptionsMonitor<PhCreativeAuthOptions> options;

        public DisablePasswordResetEmailNotification(
            ILogger<DisablePasswordResetEmailNotification> logger,
            IMailService mailService,
            IEmailBuilder emailBuilder,
            IOptionsMonitor<PhCreativeAuthOptions> options)
        {
            this.logger = logger;
            this.mailService = mailService;
            this.emailBuilder = emailBuilder;
            this.options = options;
        }

        public void Handle(SendEmailNotification notification)
        {
            if (!notification.EmailType.Equals(PasswordResetEmailType, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (notification.Message.To is null)
            {
                return;
            }

            var ssoDomains = options.CurrentValue.SsoEmailDomains;
            if (ssoDomains.Length == 0)
            {
                return;
            }

            var hasSsoRecipient = notification.Message.To
                .Any(recipient => recipient?.Address is { } address
                                  && ssoDomains.Any(domain => address.EndsWith(domain, StringComparison.OrdinalIgnoreCase)));

            if (!hasSsoRecipient)
            {
                return;
            }

            logger.LogWarning(
                "A Password Reset was attempted by {Email} but has been rejected as the address is on an SSO-managed domain",
                string.Join(", ", notification.Message.To.Select(r => r?.Address)));

            notification.HandleEmail();

            try
            {
                SendPasswordResetInformation(notification);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error sending SSO info email when password reset cancelled");
            }
        }

        private void SendPasswordResetInformation(SendEmailNotification notification)
        {
            if (notification.Message.To is null)
            {
                return;
            }

            foreach (var address in notification.Message.To.WhereNotNull())
            {
                emailBuilder.AddHeading("Password Reset Information");
                emailBuilder.AddText("You recently requested a password reset for your Happydance login. However, this will not work as you login with SSO using Microsoft. If you wish to update your password you will need to do this in your Microsoft Account and not the CMS.");
                emailBuilder.AddBreak();
                emailBuilder.AddText("HappyDance Admin");

                var message = new EmailMessage(address.Address, "Password Reset Information", emailBuilder);

                mailService.SendEmailFromDefaultAddressAsync(message);
            }
        }
    }
}
