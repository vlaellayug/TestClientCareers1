using System.Net.Mail;
using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Used for building job alert emails
    /// </summary>
    public interface IEmailBuilderService
    {
        /// <summary>
        /// Gets the email body content for an alert
        /// </summary>
        /// <param name="baseUrl">The base URL for the site</param>
        /// <param name="alert">The job alert</param>
        /// <returns>The email content</returns>
        string GenerateAlertEmailContentFor(Uri baseUrl, IJobAlert alert);

        /// <summary>
        /// Gets the email body content for the verification email
        /// </summary>
        /// <param name="baseUrl">The base URL for the site</param>
        /// <param name="subscription">The associated subscription</param>
        /// <returns>The email content</returns>
        string GenerateVerificationEmailContentFor(Uri baseUrl, JobAlertSubscription subscription);

        /// <summary>
        /// Gets the subject line for job alerts
        /// </summary>
        /// <param name="alert">The alert</param>
        /// <returns>A subject line for the emails</returns>
        string GetAlertEmailSubjectLineFor(IJobAlert alert);

        /// <summary>
        /// Gets the subject line for verification emails
        /// </summary>
        /// <param name="culture">The current culture</param>
        /// <returns>A subject line for the email</returns>
        string GetVerificationSubjectLine(string culture);

        /// <summary>
        /// Gets the message shown after a verification email has been sent after initial sign-up completed
        /// </summary>
        /// <param name="culture">The current culture</param>
        /// <returns>A message</returns>
        string GetSignUpSuccessMessage(string culture);

        /// <summary>
        /// Gets the email address alerts are sent from
        /// </summary>
        /// <returns>An email address</returns>
        MailAddress? GetFromEmail();

        /// <summary>
        /// Gets the absolute URL that can be used to unsubscribe this alert subscription
        /// </summary>
        /// <param name="baseUrl">The base URL for the site</param>
        /// <param name="alert">The alert</param>
        /// <returns>A URL</returns>
        string GetUnsubscribeUrlFor(Uri baseUrl, IJobAlert alert);

        /// <summary>
        /// Gets the absolute URL that can be used to verify a subscription belongs to the given email address
        /// </summary>
        /// <param name="baseUrl">The base URL for the site</param>
        /// <param name="subscription">The subscription to verify</param>
        /// <returns>A URL</returns>
        string GetVerificationUrlFor(Uri baseUrl, JobAlertSubscription subscription);

        /// <summary>
        /// Gets the absolute URL that can be used to re-subsscribe an alert subscription that is about to expire
        /// </summary>
        /// <param name="baseUrl">The base URL for the site</param>
        /// <param name="alert">The alert</param>
        /// <returns>A URL</returns>
        string GetResubscribeUrlFor(Uri baseUrl, IJobAlert alert);
    }
}
