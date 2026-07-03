using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Service for persistent storage of job alert subscriptions
    /// </summary>
    public interface IStorageService
    {
        /// <summary>
        /// Stores a new subscription
        /// </summary>
        /// <param name="subscription">The subscription to store</param>
        /// <returns>The subscription</returns>
        Task<JobAlertSubscription> CreateSubscriptionAsync(JobAlertSubscription subscription);

        /// <summary>
        /// Atomically creates a subscription only when the normalized email has not exceeded the recent invite limit.
        /// </summary>
        /// <param name="subscription">The subscription to store.</param>
        /// <param name="normalizedEmailPattern">Exact email or SQL LIKE pattern produced by email normalization.</param>
        /// <param name="newerThanDate">Only subscriptions newer than this date count toward the limit.</param>
        /// <param name="maxInvitesToSend">Maximum subscriptions allowed in the window.</param>
        /// <returns><c>true</c> when inserted; <c>false</c> when the limit was already reached.</returns>
        Task<bool> TryCreateSubscriptionWithinLimitAsync(JobAlertSubscription subscription, string normalizedEmailPattern, DateTime newerThanDate, int maxInvitesToSend);

        /// <summary>
        /// Removes a subscription permanently by Id
        /// </summary>
        /// <param name="id">The Id of the subscription</param>
        Task DeleteSubscriptionAsync(Guid id);


        /// <summary>
        /// Removes a subscription permanently
        /// </summary>
        /// <param name="subscription">The subscription to delete</param>
        Task DeleteSubscriptionAsync(JobAlertSubscription subscription);

        /// <summary>
        /// Gets a specific subscription
        /// </summary>
        /// <param name="id">The Id of the subscription</param>
        /// <returns>A subscription or null if not found</returns>
        Task<JobAlertSubscription?> GetSubscriptionAsync(Guid id);

        /// <summary>
        /// Updates an existing subscription
        /// </summary>
        /// <param name="subscription">The subscription data to update</param>
        Task UpdateSubscriptionAsync(JobAlertSubscription subscription);

        /// <summary>
        /// Checks whether a subscription matches the two parameters and fetches it if it does
        /// </summary>
        /// <param name="id">The Id of the subscription</param>
        /// <param name="email">The email that matches the Id</param>
        /// <returns>The subscription if found, otherwise null</returns>
        Task<JobAlertSubscription?> ValidateSubscriptionAsync(Guid id, string email);

        /// <summary>
        /// Removes ALL subscriptions matching a given email address
        /// </summary>
        /// <param name="email">The email address</param>
        Task<int> DeleteAllSubscriptionsAsync(string email);

        /// <summary>
        /// Gets all subscriptions based on status
        /// </summary>
        /// <param name="active">Fetches either active, inactive or all subscriptions</param>
        /// <returns>A list of matching subscriptions</returns>
        Task<List<JobAlertSubscription>> GetAllSubscriptionsAsync(bool? active = null);

        /// <summary>
        /// Gets all subscriptions based on email and number of days
        /// </summary>
        /// <param name="email">Fetches all subscriptions by email</param>
        /// <param name="period">The time period back to check for</param>
        /// <returns>A list of matching subscriptions</returns>
        Task<List<JobAlertSubscription>> GetAllSubscriptionsByEmailAsync(string email, TimeSpan period);

        /// <summary>
        /// Deletes ALL inactive subscriptions that are older than a given date
        /// </summary>
        /// <param name="olderThanDate">The date the subscriptions should be older than</param>
        /// <returns>The number of records affected</returns>
        Task<int> DeleteInactiveSubscriptionsAsync(DateTime olderThanDate);

        /// <summary>
        /// Deletes subscriptions that are older than the expiry months back number
        /// </summary>
        /// <param name="expiryMonths">The number of months old the subscription has to be over to be deleted</param>
        /// <returns>The number of records affected</returns>
        Task<int> DeleteExpiredSubscriptionsAsync(DateTime olderThanDate);

        /// <summary>
        /// Gets statistics about the job alerts
        /// </summary>
        /// <returns>A stats record</returns>
        Task<OverallStats> GetJobAlertStatsAsync();

        /// <summary>
        /// Inserts data a new run starts and returns the primary key Id
        /// </summary>
        Task<JobAlertRun> StartJobAlertRunAsync(DateTime dateTime);

        /// <summary>
        /// Updates data for an existing run
        /// </summary>
        /// <param name="jobAlertRun">The stats to update</param>
        Task UpdateJobAlertRunAsync(JobAlertRun jobAlertRun);

        /// <summary>
        /// Gets the last X runs
        /// </summary>
        /// <param name="maxRows">The max number of runs to return</param>
        /// <returns>A list of run stats</returns>
        Task<List<JobAlertRun>> GetLastRunsAsync(int maxRows);

        /// <summary>
        /// Atomically records the outcome of a send against a subscription. On success the failure counter resets;
        /// on failure it increments and the subscription is deactivated once consecutive failures exceed
        /// <paramref name="maxFailuresBeforeDisabling"/>. Replaces the legacy read-modify-write pattern that races
        /// under parallel sends.
        /// </summary>
        /// <param name="subscriptionId">The subscription to update.</param>
        /// <param name="success">Whether the send succeeded.</param>
        /// <param name="maxFailuresBeforeDisabling">Failure threshold above which the subscription is deactivated.</param>
        /// <param name="now">The current UTC time, used for <c>LastSendDate</c>.</param>
        Task RecordSendOutcomeAsync(Guid subscriptionId, bool success, int maxFailuresBeforeDisabling, DateTime now);
    }
}
