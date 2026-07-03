using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Represents the page that holds the Mock ATS job application form.
    /// </summary>
    [PublishedModel(ApplyPageHelper.MockApplyAlias)]
    public class MockApplicationPage : ApplicationPageBase
    {
        public MockApplicationPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public override string FormProvider => ApplicationFormProvider.FakeAts.ToString();

        /// <summary>
        /// Gets the default Mock tracking source name
        /// </summary>
        public override string Source => this.Value<string>("sourceName", fallback: Fallback.To(Fallback.Language | Fallback.DefaultValue), defaultValue: "Happydance") ?? "Happydance";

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