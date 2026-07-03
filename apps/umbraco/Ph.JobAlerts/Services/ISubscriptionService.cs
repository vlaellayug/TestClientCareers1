using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Service that handles job alert subscriptions
    /// </summary>
    public interface ISubscriptionService
    {
        /// <summary>
        /// Activates a subscription after the email has been confirmed
        /// </summary>
        /// <param name="identifier">The subscription id</param>
        /// <param name="email">The email address</param>
        /// <returns>A response</returns>
        Task<IAlertResponse> ActivateSubscriptionAsync(Guid identifier, string email);

        /// <summary>
        /// Creates a new subscription from a model
        /// </summary>
        /// <param name="subscriptionForm">The model containing the subscription details</param>
        /// <returns>The created subscription</returns>
        Task<JobAlertSubscription> CreateNewSubscriptionAsync(SubscriptionFormModel subscriptionForm);

        /// <summary>
        /// Atomically creates a new inactive subscription when the email has not exceeded the invite limit.
        /// </summary>
        /// <returns>The created subscription, or <c>null</c> when the limit was reached.</returns>
        Task<JobAlertSubscription?> TryCreateNewSubscriptionWithinLimitAsync(SubscriptionFormModel subscriptionForm, TimeSpan period);

        /// <summary>
        /// Resubscribes a subscription that already exists but is due to expire
        /// </summary>
        /// <param name="identifier">The subscription id</param>
        /// <param name="email">The email address</param>
        /// <returns>A response</returns>
        Task<IAlertResponse> ResubscribeSubscriptionAsync(Guid identifier, string email);

        /// <summary>
        /// Gets a list of all active subscriptions - these are the only ones who receive alert emails
        /// </summary>
        /// <returns>A list of active subscriptions</returns>
        Task<List<JobAlertSubscription>> GetActiveSubscriptionsAsync();

        /// <summary>
        /// Gets all subscriptions, whether active or not
        /// </summary>
        /// <returns>A list of all subscriptions</returns>
        Task<List<JobAlertSubscription>> GetAllSubscriptionsAsync();

        /// <summary>
        /// Gets all subscriptions that have not been activated
        /// </summary>
        /// <returns>A list of inactive subscriptions</returns>
        Task<List<JobAlertSubscription>> GetInactiveSubscriptionsAsync();

        /// <summary>
        /// Gets all subscriptions by email within the specified period
        /// </summary>
        /// <param name="email">The email address</param>
        /// <param name="period">The time period to consider</param>
        /// <returns>A list of matching subscriptions</returns>
        Task<List<JobAlertSubscription>> GetAllSubscriptionsByEmailAsync(string email, TimeSpan period);

        /// <summary>
        /// Attempts to normalise an email address so that variations using the "plus trick" etc. are treated as the same address
        /// </summary>
        /// <param name="email">The email address</param>
        /// <returns>The normalised email</returns>
        string NormaliseEmailAddress(string email);

        /// <summary>
        /// Checks the number of invites being created/sent isn't more than the config value <see cref="JobAlertConfig.MaxInvitesToSend"/> during a given time period
        /// </summary>
        /// <param name="email">The email address</param>
        /// <param name="period">The time period to check</param>
        /// <returns>A verification response</returns>
        Task<VerificationResponse> VerifyNumberOfSubscriptionsCreatedAsync(string email, TimeSpan period);

        /// <summary>
        /// Removes a subscription
        /// </summary>
        /// <param name="identifier">The subscription Id</param>
        /// <param name="email">The email address</param>
        /// <param name="fromAll">When true removes all subscriptions for this email; otherwise just removes this specific one</param>
        /// <returns>A response</returns>
        Task<IAlertResponse> UnsubscribeAsync(Guid identifier, string email, bool fromAll);

        /// <summary>
        /// Removes all subscriptions for an email
        /// </summary>
        /// <param name="email">The email address</param>
        /// <returns>A response</returns>
        Task<IAlertResponse> UnsubscribeEmailAsync(string email);

        /// <summary>
        /// Gets a subscription based on its Id
        /// </summary>
        /// <param name="subscriptionId">The subscription Id</param>
        /// <returns>A subscription or null if not found</returns>
        Task<JobAlertSubscription?> GetSubscriptionAsync(Guid subscriptionId);

        /// <summary>
        /// Updates a subscription
        /// </summary>
        /// <param name="subscription">The subscription data to update</param>
        Task UpdateSubscriptionAsync(JobAlertSubscription subscription);

        /// <summary>
        /// Gets statistics about job alerts
        /// </summary>
        /// <returns>A statistics model</returns>
        Task<OverallStats> GetStatsAsync();
    }
}
