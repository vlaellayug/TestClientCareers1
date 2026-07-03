using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Email;
using Ph.BasePackage.Services;
using Ph.JobAlerts.Models;
using System.Diagnostics;
using System.Net.Mail;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Service for sending out job alerts via email (that have already been created)
    /// </summary>
    public sealed class EmailAlertSendingService : IAlertSendingService
    {
        private readonly IMailService mailService;
        private readonly IEmailBuilderService emailBuilderService;
        private readonly ISubscriptionService subscriptionService;
        private readonly ILogger<EmailAlertSendingService> logger;
        private readonly IOptions<JobAlertConfig> config;

        public EmailAlertSendingService(IMailService mailService, IEmailBuilderService emailBuilderService, ISubscriptionService subscriptionService, ILogger<EmailAlertSendingService> logger, IOptions<JobAlertConfig> jobAlertConfig)
        {
            this.mailService = mailService ?? throw new ArgumentNullException(nameof(mailService));
            this.emailBuilderService = emailBuilderService ?? throw new ArgumentNullException(nameof(emailBuilderService));
            this.subscriptionService = subscriptionService ?? throw new ArgumentNullException(nameof(subscriptionService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.config = jobAlertConfig ?? throw new ArgumentNullException(nameof(jobAlertConfig));
        }


        /// <summary>
        /// Sends the given alerts that are built with the <see cref="IEmailBuilderService"/> and sent with the <see cref="IMailService"/>. The <see cref="ISubscriptionService"/> is then called to update the record.
        /// </summary>
        /// <param name="alerts">The alerts to send</param>
        /// <returns>A response containing details of what happened</returns>
        public async Task<SendAlertsResponse> SendAlertsAsync(Uri baseUrl, List<IJobAlert> alerts, CancellationToken cancellationToken)
        {
            var response = new SendAlertsResponse();

            if (alerts == null)
            {
                logger.LogWarning("Job Alerts: The alerts to send were null so aborting");
                return response;
            }

            cancellationToken.ThrowIfCancellationRequested();

            var emailFrom = this.emailBuilderService.GetFromEmail() ?? throw new InvalidOperationException("Job Alerts: Fatal Error sending job alert emails. The from email address could not be retrieved and was null."); // if your builder can accept a token, pass it

            var sw = Stopwatch.StartNew();
            logger.LogInformation("Job Alerts: About to send {count} job alerts from {email}...", alerts.Count, emailFrom.Address);

            try
            {
                foreach (var alert in alerts)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    bool result = await SendAlertEmailAsync(baseUrl, alert, emailFrom, cancellationToken);

                    if (result) response.EmailsSent++;
                    else response.FailedEmails++;

                    await UpdateSubscriptionAsync(alert, result, cancellationToken);
                }

                response.Completed = true;
            }
            catch (OperationCanceledException)
            {
                // Cooperative cancel: return partial progress
                logger.LogInformation("Job Alerts: Send cancelled. Sent {sent}, failed {failed}.", response.EmailsSent, response.FailedEmails);
                response.Completed = false;
            }
            finally
            {
                sw.Stop();
                response.TimeToComplete = sw.Elapsed;
                response.DateFinished = response.DateStarted.Add(sw.Elapsed);
            }

            return response;
        }

        /// <summary>
        /// This updates the subscription associated with the job alert with statistics
        /// </summary>
        /// <param name="alert">The job alert</param>
        /// <param name="ok">Whether the alert ran succesfully or not</param>
        private async Task UpdateSubscriptionAsync(IJobAlert alert, bool ok, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var subscription = await subscriptionService.GetSubscriptionAsync(alert.SubscriptionId);

            if (subscription == null)
            {
                logger.LogWarning("Job Alerts: Couldn't retrieve subscription {id} to update it", alert.SubscriptionId);
                return;
            }

            if (ok)
            {
                subscription.EmailsSent++;
                subscription.FailedCount = 0;
            }
            else
            {
                subscription.FailedCount++;

                if (subscription.FailedCount > config.Value.MaxFailuresBeforeDisabling)
                {
                    subscription.Active = false;
                    logger.LogWarning("Job Alerts: Disabling subscription {id} because the number of consecutive failures is more than {num}", alert.SubscriptionId, config.Value.MaxFailuresBeforeDisabling);
                }
            }

            subscription.LastSendDate = DateTime.Now;

            await subscriptionService.UpdateSubscriptionAsync(subscription);
        }

        /// <summary>
        /// Sends the job alert email using the configured <see cref="IMailService"/>
        /// </summary>
        /// <param name="alert">The alert to send</param>
        /// <param name="fromEmailAddress">The from mail address from which the email will appear to be sent from</param>
        /// <returns>True if sent; otherwise false</returns>
        private async Task<bool> SendAlertEmailAsync(Uri baseUrl, IJobAlert alert, MailAddress fromEmailAddress, CancellationToken cancellationToken = default)
        {
            var message = GenerateEmailMessage(baseUrl, alert);

            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await this.mailService.SendEmailAsync(fromEmailAddress, message, handleExceptions: false, cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "Job Alerts: Error sending alert to {alert}", alert.EmailTo);
                return false;
            }
        }

        /// <inheritdoc />
        public async Task<SendOutcome> SendOneAsync(Uri baseUrl, JobAlertPendingSend item, IJobAlert alert, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(alert);

            cancellationToken.ThrowIfCancellationRequested();

            // Permanent skip: subscription was deactivated or removed since the row was enqueued.
            var subscription = await subscriptionService.GetSubscriptionAsync(alert.SubscriptionId);
            if (subscription is null)
            {
                return SendOutcome.Permanent("Subscription no longer exists");
            }
            if (!subscription.Active)
            {
                return SendOutcome.Permanent("Subscription is inactive");
            }

            // Staging guard: when a non-empty RecipientAllowlist is configured, only matching addresses are sent.
            // Skipped rows are marked Permanent (Dead) so they don't churn through retries — useful for shadow runs
            // where the dashboard's "Dead" count tells you how many would have been emailed.
            if (!RecipientAllowlist.Allows(alert.EmailTo, config.Value.RecipientAllowlist))
            {
                logger.LogInformation("Job Alerts: Skipping {EmailTo} (subscription {SubscriptionId}) — not on RecipientAllowlist.", alert.EmailTo, alert.SubscriptionId);
                return SendOutcome.Permanent("Recipient not on allowlist (staging mode)");
            }

            var fromAddress = this.emailBuilderService.GetFromEmail();
            if (fromAddress is null)
            {
                // This is a configuration problem, not a per-row failure. Surface as transient so it backs off and retries
                // once an operator fixes the config — without prematurely killing the row.
                return SendOutcome.Transient("From email address could not be resolved");
            }

            EmailMessage message;
            try
            {
                message = GenerateEmailMessage(baseUrl, alert);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Job Alerts: Error building email for pending send {PendingId} (subscription {SubscriptionId}).", item.Id, alert.SubscriptionId);
                return FailureClassifier.Classify(ex);
            }

            try
            {
                await mailService.SendEmailAsync(fromAddress, message, handleExceptions: false, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                var outcome = FailureClassifier.Classify(ex);
                logger.LogWarning(ex, "Job Alerts: Send failed ({Kind}) for {SubscriptionId} attempt {Attempt}: {Reason}",
                    outcome.Kind, alert.SubscriptionId, item.AttemptCount, outcome.Reason);
                return outcome;
            }

            return SendOutcome.Success;
        }

        /// <summary>
        /// Generates the contents for the email message to be sent (but doesn't send)
        /// </summary>
        /// <param name="alert">The alert the message is based on</param>
        /// <returns>An email message</returns>
        private EmailMessage GenerateEmailMessage(Uri baseUrl, IJobAlert alert)
        {
            string emailBody = this.emailBuilderService.GenerateAlertEmailContentFor(baseUrl, alert);

            string subject = this.emailBuilderService.GetAlertEmailSubjectLineFor(alert);

            var message = new EmailMessage(alert.EmailTo, subject, emailBody);

            //string unsubscribeUrl = this.emailBuilderService.GetUnsubscribeUrlFor(alert); // removed for now as doesn't really work
            //message.CustomHeaders.Add("List-Unsubscribe", $"<{unsubscribeUrl}>");
            //message.CustomHeaders.Add("List-Unsubscribe-Post", "List-Unsubscribe=One-Click");

            return message;
        }
    }
}
