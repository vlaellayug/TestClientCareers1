using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Represents the Recognition Settings
    /// </summary>
    /// <remarks>
    /// Most of these are accessed directly in the Recognitions services email builder
    /// </remarks>
    public sealed class RecognitionsSettings : PublishedContentModel
    {
        public RecognitionsSettings(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the email subject line
        /// </summary>
        public string Subject => this.Value<string>("subject") ?? string.Empty;

        /// <summary>
        /// Gets the HTML code for the email body
        /// </summary>
        public string HtmlTemplate => this.Value<string>("htmlTemplate") ?? string.Empty;

        /// <summary>
        /// Gets the from email
        /// </summary>
        public string FromEmail => this.Value<string>("fromEmail") ?? string.Empty;

        /// <summary>
        /// Gets the from name
        /// </summary>
        public string FromName => this.Value<string>("fromName") ?? string.Empty;
    }
}
