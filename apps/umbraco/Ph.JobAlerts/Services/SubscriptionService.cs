using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services
{
    /// <inheritdoc />
    /// <remarks>
    /// This creates and manages job alert subscriptions and stores them using the configured <see cref="IStorageService"/>
    /// </remarks>
    public sealed class SubscriptionService : ISubscriptionService
    {
        private readonly IStorageService storageService;
        private readonly ILogger<SubscriptionService> logger;
        private readonly IOptions<JobAlertConfig> jobAlertConfig;

        public SubscriptionService(IStorageService storageService, IOptions<JobAlertConfig> jobAlertConfig, ILogger<SubscriptionService> logger)
        {
            this.storageService = storageService ?? throw new ArgumentNullException(nameof(storageService));
            this.jobAlertConfig = jobAlertConfig ?? throw new ArgumentNullException(nameof(jobAlertConfig));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public async Task<JobAlertSubscription> CreateNewSubscriptionAsync(SubscriptionFormModel subscriptionForm)
        {
            var subscription = CreateSubscription(subscriptionForm);

            subscription = await storageService.CreateSubscriptionAsync(subscription);
            logger.LogInformation("Job Alerts: Created new subscription: {subscription}", subscription);

            return subscription;
        }

        /// <inheritdoc />
        public async Task<JobAlertSubscription?> TryCreateNewSubscriptionWithinLimitAsync(SubscriptionFormModel subscriptionForm, TimeSpan period)
        {
            var subscription = CreateSubscription(subscriptionForm);
            var normalizedEmailPattern = NormaliseEmailAddress(subscription.Email);
            var newerThanDate = DateTime.Now.Subtract(period);

            var inserted = await storageService.TryCreateSubscriptionWithinLimitAsync(subscription, normalizedEmailPattern, newerThanDate, jobAlertConfig.Value.MaxInvitesToSend);
            if (!inserted)
            {
                logger.LogInformation(
                    "Job Alerts: subscription for {Email} was not created because the invite limit of {MaxInvitesToSend} in {InvitePeriod} was reached.",
                    subscription.Email,
                    jobAlertConfig.Value.MaxInvitesToSend,
                    period);
                return null;
            }

            logger.LogInformation("Job Alerts: Created new subscription: {subscription}", subscription);
            return subscription;
        }

        /// <inheritdoc />
        /// <remarks>
        /// Activates an existing subscription once the email address is confirmed.
        /// </remarks>
        public async Task<IAlertResponse> ActivateSubscriptionAsync(Guid identifier, string email)
        {
            var subscription = await storageService.ValidateSubscriptionAsync(identifier, email);

            if (subscription == null)
            {
                logger.LogInformation("Job Alerts: Failed to activate subscription {identifier} for {email} as not found", identifier, email);
                return new AlertResponse(false, $"Could not find a subscription for {identifier} matching email {email} to activate.");
            }

            subscription.Active = true;
            await storageService.UpdateSubscriptionAsync(subscription);
            logger.LogInformation("Job Alerts: Activated subscription {identifier} for {email}", identifier, email);

            return new AlertResponse(true, $"Activated subscription for {email}");
        }

        /// <inheritdoc />
        /// <remarks>
        /// Renews a subscription that is about to expire
        /// </remarks>
        public async Task<IAlertResponse> ResubscribeSubscriptionAsync(Guid identifier, string email)
        {
            var subscription = await storageService.ValidateSubscriptionAsync(identifier, email);

            if (subscription == null)
            {
                logger.LogInformation("Job Alerts: Failed to re-subscribe subscription {identifier} for {email} as not found", identifier, email);
                return new AlertResponse(false, $"Could not find a subscription for {identifier} matching email {email} to re-subscribe.");
            }

            subscription.Active = true;
            subscription.CreateDate = DateTime.Now; // Reset the create date which renews the subscription

            await storageService.UpdateSubscriptionAsync(subscription);
            logger.LogInformation("Job Alerts: Re-subscribe subscription {identifier} for {email}", identifier, email);

            return new AlertResponse(true, $"Re-subscribed subscription for {email}");
        }

        /// <inheritdoc />
        /// <remarks>
        /// Removes a subscription with an option to remove all subscriptions using the same email.
        /// </remarks>
        public async Task<IAlertResponse> UnsubscribeAsync(Guid identifier, string email, bool fromAll)
        {
            try
            {
                var subscription = await storageService.ValidateSubscriptionAsync(identifier, email);

                if (subscription == null)
                {
                    logger.LogInformation("Job Alerts: Failed to find subscription {identifier} for {email} to unsubscribe from", identifier, email);
                    return new AlertResponse(false, $"Failed to find a subscription matching subscription {identifier} for email address {email}.");
                }

                if (fromAll)
                {
                    int count = await storageService.DeleteAllSubscriptionsAsync(email);
                    logger.LogInformation("Job Alerts: Deleted ALL {count} subscriptions for {email}", count, email);
                    return new AlertResponse(true, $"Deleted all {count} subscriptions for {email}");
                }
                else
                {
                    await storageService.DeleteSubscriptionAsync(subscription);
                    logger.LogInformation("Job Alerts: Deleted subscription {identifier} for {email}", identifier, email);
                    return new AlertResponse(true, $"Deleted subscription for {identifier}");
                }
            }
            catch (Exception ex)
            {
                logger.LogInformation(ex, "Job Alerts: Error unsubscribing {identifier} for {email}", identifier, email);
                return new AlertResponse(false, $"Sorry, an error occurred when trying to remove the subscription id {identifier} for {email}. Please try again later.");
            }
        }

        /// <inheritdoc />
        public async Task<IAlertResponse> UnsubscribeEmailAsync(string email)
        {
            try
            {
                int count = await storageService.DeleteAllSubscriptionsAsync(email);
                logger.LogInformation("Job Alerts: Deleted {count} subscriptions for {email}", count, email);
                return new AlertResponse(true, $"Deleted {count} subscriptions for {email}");
            }
            catch (Exception ex)
            {
                logger.LogInformation(ex, "Job Alerts: Error unsubscribing for {email}", email);
                return new AlertResponse(false, $"Sorry, an error occurred when trying to remove the subscription for {email}. Please try again later.");
            }
        }

        /// <inheritdoc />
        public async Task<VerificationResponse> VerifyNumberOfSubscriptionsCreatedAsync(string email, TimeSpan period)
        {
            var jobAlertSubscriptions = await GetAllSubscriptionsByEmailAsync(email, period);

            var response = new VerificationResponse()
            {
                NumberOfSubscriptions = jobAlertSubscriptions.Count,
                MaxAllowedSubscriptions = jobAlertConfig.Value.MaxInvitesToSend,
                IsValid = jobAlertSubscriptions.Count < jobAlertConfig.Value.MaxInvitesToSend,
                InvitePeriod = jobAlertConfig.Value.InvitePeriod
            };

            return response;
        }

        /// <inheritdoc />
        public async Task<List<JobAlertSubscription>> GetAllSubscriptionsByEmailAsync(string email, TimeSpan period)
        {
            email = NormaliseEmailAddress(email);
            return await storageService.GetAllSubscriptionsByEmailAsync(email, period);
        }

        /// <inheritdoc />
        public string NormaliseEmailAddress(string email)
        {
            email = email.Trim();

            var parts = email.Split('@');
            var name = parts[0];
            var domain = parts[1].ToLowerInvariant();

            var plusIndex = name.IndexOf('+');
            if (plusIndex != -1)
            {
                name = string.Concat(name.AsSpan(0, plusIndex), "%");
            }

            email = $"{name}@{domain}";
            return email;
        }

        private static JobAlertSubscription CreateSubscription(SubscriptionFormModel subscriptionForm)
        {
            return new JobAlertSubscription()
            {
                Id = Guid.NewGuid(),
                Active = false,
                CreateDate = DateTime.Now,
                Email = subscriptionForm.Email.Trim(),
                Query = subscriptionForm.Query,
                Culture = subscriptionForm.Culture
            };
        }

        /// <inheritdoc />
        public async Task<List<JobAlertSubscription>> GetActiveSubscriptionsAsync()
        {
            return await storageService.GetAllSubscriptionsAsync(active: true);
        }

        /// <inheritdoc />
        public async Task<List<JobAlertSubscription>> GetAllSubscriptionsAsync()
        {
            return await storageService.GetAllSubscriptionsAsync();
        }

        /// <inheritdoc />
        public async Task<List<JobAlertSubscription>> GetInactiveSubscriptionsAsync()
        {
            return await storageService.GetAllSubscriptionsAsync(active: false);
        }

        /// <inheritdoc />
        public async Task<JobAlertSubscription?> GetSubscriptionAsync(Guid subscriptionId)
        {
            return await storageService.GetSubscriptionAsync(subscriptionId);
        }

        /// <inheritdoc />
        public async Task UpdateSubscriptionAsync(JobAlertSubscription subscription)
        {
            await storageService.UpdateSubscriptionAsync(subscription);
        }

        /// <inheritdoc />
        public async Task<OverallStats> GetStatsAsync()
        {
            return await storageService.GetJobAlertStatsAsync();
        }
    }
}
