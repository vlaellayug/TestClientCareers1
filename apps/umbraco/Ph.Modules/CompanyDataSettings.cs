using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules
{
    /// <summary>
    /// Represents the company data settings (used by GPT)
    /// </summary>
    public class CompanyDataSettings : PublishedContentModel
    {
        public CompanyDataSettings(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the value proposition
        /// </summary>
        public string ValueProposition => this.Value<string>("valueProposition") ?? string.Empty;

        /// <summary>
        /// Gets the sectors the company operates within
        /// </summary>
        public IEnumerable<string> Sectors => this.Value<IEnumerable<string>>("companySectors") ?? [];

        /// <summary>
        /// Gets the global regions the company operates in
        /// </summary>
        public IEnumerable<string> Regions => this.Value<IEnumerable<string>>("companyRegion") ?? [];

        /// <summary>
        /// Gets the preferred tone of voice
        /// </summary>
        public IEnumerable<string> ToneOfVoice => this.Value<IEnumerable<string>>("toneOfVoice") ?? [];

        /// <summary>
        /// Gets the cultural values important to the company
        /// </summary>
        public IEnumerable<string> CulturalValues => this.Value<IEnumerable<string>>("culturalValues") ?? [];
    }
}
