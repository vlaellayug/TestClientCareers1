namespace Ph.JobAlerts.Models
{
    /// <summary>
    /// Represents the response to a <see cref="Services.ISubscriptionService.VerifyNumberOfSubscriptionsCreated(string, int)"/> request
    /// </summary>
    public class VerificationResponse
    {
        /// <summary>
        /// Gets the number of current subscriptions for the given email address
        /// </summary>
        public int NumberOfSubscriptions { get; internal set; }

        /// <summary>
        /// Gets the maximum number of subscriptions that can be created for a given email address
        /// </summary>
        public int MaxAllowedSubscriptions { get; internal set; }

        /// <summary>
        /// Gets the time period in which the <see cref="MaxAllowedSubscriptions"/> can be made
        /// </summary>
        public TimeSpan InvitePeriod { get; internal set; }

        /// <summary>
        /// Gets whether the number is valid based on the limits we set in <see cref="JobAlertConfig.MaxInvitesToSend"/>
        /// </summary>
        public bool IsValid { get; internal set; }
    }
}
