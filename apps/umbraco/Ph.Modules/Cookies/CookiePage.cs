using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Cookies
{
    /// <summary>
    /// Represents the Cookie info page
    /// </summary>
    [PublishedModel("cookies")]
    public sealed class CookiePage : StandardContentModelBase, IHasBodyText
    {
        public CookiePage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the main body rich-text content (cookie policy)
        /// </summary>
        public RichTextValue? BodyText => this.GetRichText("bodyText");

        /// <summary>
        /// Gets the cookie categories.
        /// </summary>
        public IEnumerable<CookieCategorySummary>? CookieCategories => this.Children<CookieCategory>()?.Select(x => new CookieCategorySummary(x));

        /// <summary>
        /// Gets the notification message shown after a candidate updates their preferences
        /// </summary>
        public IHtmlEncodedString NotificationText => this.Value<IHtmlEncodedString>("notificationText", fallback: Fallback.ToLanguage) ?? new HtmlEncodedString("Thank you, your preferences have been updated.");

        /// <summary>
        /// Whether to show the clear data button
        /// </summary>
        public bool ClearDataButton => this.Value<bool>("clearDataButton");

        /// <summary>
        /// The clear data message
        /// </summary>
        public IHtmlEncodedString ClearDataText => this.Value<IHtmlEncodedString>("clearDataText", fallback: Fallback.ToLanguage) ?? new HtmlEncodedString("Clear Data");

        /// <summary>
        /// The button label
        /// </summary>
        public string ClearDataButtonLabel => this.Value<string>("clearDataButtonLabel", fallback: Fallback.ToLanguage) ?? "Clear Website Cookies";

        /// <summary>
        /// The message shown after data cleared
        /// </summary>
        public IHtmlEncodedString ClearDataComplete => this.Value<IHtmlEncodedString>("clearDataComplete", fallback: Fallback.ToLanguage) ?? new HtmlEncodedString("Your data has been cleared");

        /// <summary>
        /// A flag set when the data has been cleared
        /// </summary>
        public bool DataCleared { get; internal set; }

        /// <summary>
        /// The consent text
        /// </summary>
        public IHtmlEncodedString? ConsentText => this.Value<IHtmlEncodedString>("cookieConsentText", fallback: Fallback.ToLanguage);

        /// <summary>
        /// The required category to display external videos on the website
        /// </summary>
        public string? RequiredCategoryConsent
        {
            get
            {
                var requiredCategoryConsent = this.Value<IPublishedContent>("requiredCategoryConsent");

                if (requiredCategoryConsent == null) return string.Empty;

                return requiredCategoryConsent.Value<string>("code");
            }
        }
    }
}