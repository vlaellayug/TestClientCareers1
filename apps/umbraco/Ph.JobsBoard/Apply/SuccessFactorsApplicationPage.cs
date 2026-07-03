using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Represents the page that holds the SAP SuccessFactors job application form.
    /// </summary>
    [PublishedModel(ApplyPageHelper.SuccessFactorsApplyAlias)]
    public sealed class SuccessFactorsApplicationPage : ApplicationPageBase
    {
        public SuccessFactorsApplicationPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public override string FormProvider => ApplicationFormProvider.SuccessFactors.ToString();

        /// <summary>
        /// Get whether at least one education entry is required
        /// </summary>
        public bool EducationRequired => this.Value<bool>("educationRequired", fallback: Fallback.ToDefaultLanguage);

        /// <summary>
        /// Get whether at least one work experience entry is required
        /// </summary>
        public bool WorkExperienceRequired => this.Value<bool>("workExperienceRequired", fallback: Fallback.ToDefaultLanguage);

        // Job Application Details

        /// <summary>
        /// Job Application Details Heading: Section heading for the job-application-specific
        /// extras (ethnicity, EEO, criminal-conviction, etc.) that sit between the candidate
        /// section and work experience on the SuccessFactors form.
        /// </summary>
        public string JobApplicationDetailsHeading => this.Value<string>("jobApplicationDetailsHeading", fallback: Fallback.ToDefaultLanguage) ?? "Application Details";

        /// <summary>
        /// Job Application Details Copy: Optional intro copy for the Application Details section.
        /// </summary>
        public IHtmlEncodedString? JobApplicationDetailsCopy => this.Value<IHtmlEncodedString>("jobApplicationDetailsCopy", fallback: Fallback.ToDefaultLanguage);
    }
}