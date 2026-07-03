using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Represents the page that holds the Greenhouse job application form.
    /// </summary>
    [PublishedModel(ApplyPageHelper.GreenhouseApplyAlias)]
    public sealed class GreenhouseApplicationPage : ApplicationPageBase
    {
        public GreenhouseApplicationPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public override string FormProvider => ApplicationFormProvider.Greenhouse.ToString();

        /// <summary>
        /// Gets the default Greenhouse tracking source name
        /// </summary>
        public override string Source => this.Value<string>("sourceName", fallback: Fallback.To(Fallback.Language | Fallback.DefaultValue), defaultValue: "Happydance") ?? "Happydance";

        /// <summary>
        /// Gets whether to use a dynamic source from gh_src referrer when present. This overrides the SourceName.
        /// gh_src must be added to referrer.js for this to work correctly.
        /// </summary>
        public bool DynamicSource => this.Value<bool>("dynamicSource");

        /// <summary>
        /// Get whether at least one education entry is required
        /// </summary>
        public bool EducationRequired => this.Value<bool>("educationRequired", fallback: Fallback.ToDefaultLanguage);

        /// <summary>
        /// Get whether at least one employment history entry is required
        /// </summary>
        public bool EmploymentRequired => this.Value<bool>("employmentRequired", fallback: Fallback.ToDefaultLanguage);
    }
}