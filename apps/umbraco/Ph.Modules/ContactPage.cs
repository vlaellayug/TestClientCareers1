using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Represents the Contact Us Page
    /// </summary>
    public sealed class ContactPage : StandardContentModelBase
    {
        public ContactPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the URL of the Google Map iFrame
        /// </summary>
        public string? GoogleMapUrl => this.Value<string>("googleMap");


        /// <summary>
        /// Gets the enquiry heading
        /// </summary>
        public string? EnquireHeading => this.Value<string>("enquireHeading", fallback: Fallback.ToLanguage);
    }
}