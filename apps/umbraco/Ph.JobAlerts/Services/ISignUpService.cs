using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Service for creating new subscriptions
    /// </summary>
    public interface ISignUpService
    {
        /// <summary>
        /// Creates the new pending subscription record and sends a verification email
        /// </summary>
        /// <param name="form">The submitted form data</param>
        /// <returns>A response</returns>
        Task<AlertResponse> CreateNewSubscription(Uri baseUrl, SubscriptionFormModel form, CancellationToken cancellationToken = default);
    }
}