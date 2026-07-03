using System.Net.Mail;
using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Email;
using Umbraco.Cms.Core.Configuration.Models;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// A service for sending out emails using MailKit. Use in conjunction with <see cref="IEmailMessage"/> to construct messages.
    /// </summary>
    public class MailKitService : MailServiceBase
    {
        private readonly ILogger<MailKitService> logger;
        private readonly IOptions<GlobalSettings> globalSettings;

        /// <summary>
        /// Instantiate a new instance of the MailKit email service
        /// </summary>
        /// <param name="mailConfig">The mail configuration options</param>
        /// <param name="logger">The logging service</param>
        /// <param name="globalSettings">The Umbraco global settings which contains the SMTP config</param>
        public MailKitService(IOptions<MailConfig> mailConfig, ILogger<MailKitService> logger, IOptions<GlobalSettings> globalSettings) : base(mailConfig)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.globalSettings = globalSettings;
        }

        /// <summary>
        /// Sends a mail message from the specified mail address asynchronously
        /// </summary>
        /// <param name="from">The from address. If this is null or empty then it will send using the default email address.
        /// </param>
        /// <param name="message">The message to send</param>
        /// <param name="handleExceptions">Whether to handle send exceptions. It won't handle SMTP config exceptions as these should always be thrown. The default is based on the value in <see cref="MailConfig"/></param>
        /// <param name="cancellationToken">Optional token for cancelling send</param>
        public override async Task SendEmailAsync(
            MailAddress from,
            IEmailMessage message,
            bool? handleExceptions = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(message);

            if (from.Address.InvariantEquals(mailConfig.Value.TestEmailAddress))
            {
                logger.LogInformation("Ignored sending email as from test example domain - {TestEmailAddress}", mailConfig.Value.TestEmailAddress);
                return;
            }

            handleExceptions ??= mailConfig.Value.HandleExceptionsDefault;

            var smtp = globalSettings.Value.Smtp ?? throw new InvalidOperationException("SMTP settings are not configured.");

            using var emailMessage = message.ToMailKitMessage(from); // MimeMessage
            using var client = new MailKit.Net.Smtp.SmtpClient();

            // Treat localhost variants as "no TLS, no auth"
            static bool IsLocalHost(string? host) =>
                !string.IsNullOrWhiteSpace(host) &&
                (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                 || host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
                 || host.Equals("::1", StringComparison.OrdinalIgnoreCase));

            var isLocal = IsLocalHost(smtp.Host);

            // Choose TLS mode explicitly
            var socketOptions =
                isLocal ? MailKit.Security.SecureSocketOptions.None
                : smtp.Port == 465 ? MailKit.Security.SecureSocketOptions.SslOnConnect
                : MailKit.Security.SecureSocketOptions.StartTlsWhenAvailable;

            try
            {
                await client.ConnectAsync(smtp.Host, smtp.Port, socketOptions, cancellationToken);

                // Only authenticate when:
                // - NOT localhost, AND
                // - credentials provided, AND
                // - server actually advertises AUTH capability
                var haveCreds = !string.IsNullOrWhiteSpace(smtp.Username) && !string.IsNullOrWhiteSpace(smtp.Password);
                var canAuth = client.Capabilities.HasFlag(MailKit.Net.Smtp.SmtpCapabilities.Authentication);

                if (!isLocal && haveCreds && canAuth)
                {
                    client.AuthenticationMechanisms.Remove("XOAUTH2"); // prefer simple user/pass if configured
                    await client.AuthenticateAsync(smtp.Username, smtp.Password, cancellationToken);
                }
                else if (isLocal && haveCreds)
                {
                    // Papercut/localhost: skip auth even if creds are present
                    logger.LogDebug("SMTP auth skipped for localhost.");
                }
                else if (haveCreds && !canAuth)
                {
                    // Non-local host but no AUTH capability — skip to avoid NotSupportedException
                    logger.LogWarning("SMTP server {Host}:{Port} does not advertise AUTH; skipping authentication.", smtp.Host, smtp.Port);
                }

                // Pickup-directory support (optional, if you use it in Umbraco settings)
                if (smtp.DeliveryMethod == SmtpDeliveryMethod.SpecifiedPickupDirectory &&
                    !string.IsNullOrWhiteSpace(smtp.PickupDirectoryLocation))
                {
                    var file = Path.Combine(smtp.PickupDirectoryLocation, $"{Guid.NewGuid():N}.eml");
                    await emailMessage.WriteToAsync(file, cancellationToken);
                }
                else
                {
                    // Network send
                    await client.SendAsync(emailMessage, cancellationToken);
                }

                if (mailConfig.Value.LogSentMail)
                {
                    var to = string.Join(",", emailMessage.To.Select(a => a.ToString()));
                    var fromHeader = string.Join(",", emailMessage.From.Select(a => a.ToString()));
                    logger.LogInformation("Sent email {MessageId} to {To} from {From} subject {Subject}",
                        emailMessage.MessageId, to, fromHeader, emailMessage.Subject);
                }
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("Email send cancelled for subject {Subject}", emailMessage?.Subject);
                throw; // preserve cooperative cancellation
            }
            catch (MailKit.Net.Smtp.SmtpCommandException ex)
            {
                logger.LogError(ex, "SMTP command error {StatusCode} while sending {MessageId} ({Subject})",
                    ex.StatusCode, emailMessage?.MessageId, emailMessage?.Subject);
                if (!handleExceptions.Value) throw;
            }
            catch (MailKit.Net.Smtp.SmtpProtocolException ex)
            {
                logger.LogError(ex, "SMTP protocol error while sending {MessageId} ({Subject})",
                    emailMessage?.MessageId, emailMessage?.Subject);
                if (!handleExceptions.Value) throw;
            }
            catch (MailKit.ServiceNotAuthenticatedException ex)
            {
                logger.LogError(ex, "SMTP not authenticated while sending {MessageId} ({Subject})",
                    emailMessage?.MessageId, emailMessage?.Subject);
                if (!handleExceptions.Value) throw;
            }
            catch (MailKit.ServiceNotConnectedException ex)
            {
                logger.LogError(ex, "SMTP not connected while sending {MessageId} ({Subject})",
                    emailMessage?.MessageId, emailMessage?.Subject);
                if (!handleExceptions.Value) throw;
            }
            catch (IOException ex) // network hiccups
            {
                logger.LogError(ex, "I/O error while sending {MessageId} ({Subject})",
                    emailMessage?.MessageId, emailMessage?.Subject);
                if (!handleExceptions.Value) throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error sending email {MessageId} ({Subject})",
                    emailMessage?.MessageId, emailMessage?.Subject);
                if (!handleExceptions.Value) throw;
            }
            finally
            {
                try
                {
                    if (client.IsConnected)
                        await client.DisconnectAsync(true, CancellationToken.None); // don't re-use a cancelled token here
                }
                catch
                {
                    // swallow disconnect errors; we're already finishing
                }
            }
        }
    }
}