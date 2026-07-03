using Ph.Modules;
using Ph.Modules.Services;
using Ph.Recognitions.Models;
using System.Net.Mail;
using System.Reflection;
using System.Text;

namespace Ph.Recognitions.Services
{
    /// <summary>
    /// Service for building and configuring email messages related to recognitions.
    /// This service handles subject and body template processing, and manages "From" email addresses.
    /// </summary>
    public class EmailBuilderService : IEmailBuilderService
    {
        private RecognitionsSettings? _recognitionSettings = null;
        private readonly ISiteService _siteService;

        // Static field to cache PropertyInfo array for the Recognition type
        private static readonly PropertyInfo[] CachedProperties = typeof(Recognition).GetProperties();

        public EmailBuilderService(ISiteService siteService)
        {
            _siteService = siteService;
        }

        /// <summary>
        /// Gets the email subject line by replacing placeholders in the subject template with values from the recognition object.
        /// </summary>
        /// <param name="recognition">The recognition object containing the values to replace placeholders in the subject template.</param>
        /// <returns>The email subject line with placeholders replaced by recognition values.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the subject line is empty after placeholders are replaced.</exception>
        public string GetEmailSubjectFor(Recognition recognition)
        {
            var subject = ReplacePlaceholders(recognition, RecognitionsSettings.Subject);

            if (string.IsNullOrEmpty(subject))
                throw new InvalidOperationException("Subject line is empty!");

            return subject;
        }

        /// <summary>
        /// Gets the email content by replacing placeholders in the HTML template with values from the recognition object.
        /// </summary>
        /// <param name="recognition">The recognition object containing the values to replace placeholders in the HTML template.></param>
        /// <returns>The email content with placeholders replaced.</returns>
        /// <exception cref="Exception">Thrown when the HTML template is empty after placeholders are replaced.</exception>
        public string GetEmailContentFor(Recognition recognition)
        {
            var htmlContent = ReplacePlaceholders(recognition, RecognitionsSettings.HtmlTemplate);

            if (string.IsNullOrEmpty(htmlContent))
                throw new InvalidOperationException("HTML template is empty!");

            return htmlContent;
        }

        /// <summary>
        /// Gets the "From" email address for sending emails.
        /// </summary>
        /// <returns>A <see cref="MailAddress"/> object representing the "From" email address.</returns>       
        public MailAddress GetFromEmailAddress()
        {
            if (string.IsNullOrEmpty(RecognitionsSettings.FromEmail))
            {
                throw new InvalidOperationException("From email address is not configured.");
            }

            return new MailAddress(RecognitionsSettings.FromEmail, RecognitionsSettings.FromName);
        }

        /// <summary>
        /// Replaces the placeholders in a string with this format {{PropertyName}}
        /// </summary>
        /// <param name="recognition">An object whose properties will be used for replacement</param>
        /// <param name="text">The text containing placeholders to be replaced</param>
        /// <returns>A string with placeholders replaced by property values</returns>
        private static string ReplacePlaceholders(Recognition recognition, string text)
        {
            var sb = new StringBuilder(text);

            foreach (var property in CachedProperties)
            {
                var placeholder = "{{" + property.Name + "}}";
                var value = property.GetValue(recognition, null)?.ToString() ?? string.Empty;

                sb.Replace(placeholder, value);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Retrieves the recognition settings from the site service. 
        /// These settings include templates and email configurations used for building emails.
        /// </summary>
        private RecognitionsSettings RecognitionsSettings => _recognitionSettings ??= _siteService.GetRecognitionSettings() ??
                        throw new ArgumentNullException(nameof(_recognitionSettings), "The recognition settings have not been configured");
    }
}
