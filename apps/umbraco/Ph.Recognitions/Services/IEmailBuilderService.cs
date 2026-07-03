using Ph.Recognitions.Models;
using System.Net.Mail;

namespace Ph.Recognitions.Services
{
    /// <summary>
    /// Service for building and configuring email messages related to recognitions.
    /// This service handles subject and body template processing, and manages "From" email addresses.
    /// </summary>
    public interface IEmailBuilderService
    {
        /// <summary>
        /// Gets the email content by replacing placeholders in the HTML template with values from the recognition object.
        /// </summary>
        /// <param name="recognition"The recognition object containing the values to replace placeholders in the HTML template.></param>
        /// <returns>The email content with placeholders replaced.</returns>
        /// <exception cref="Exception">Thrown when the HTML template is empty after placeholders are replaced.</exception>
        string GetEmailContentFor(Recognition recognition);

        /// <summary>
        /// Gets the email subject line by replacing placeholders in the subject template with values from the recognition object.
        /// </summary>
        /// <param name="recognition">The recognition object containing the values to replace placeholders in the subject template.</param>
        /// <returns>The email subject line with placeholders replaced by recognition values.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the subject line is empty after placeholders are replaced.</exception>
        string GetEmailSubjectFor(Recognition recognition);

        /// <summary>
        /// Gets the "From" email address for sending emails.
        /// </summary>
        /// <returns>A <see cref="MailAddress"/> object representing the "From" email address.</returns>       
        MailAddress GetFromEmailAddress();
    }
}
