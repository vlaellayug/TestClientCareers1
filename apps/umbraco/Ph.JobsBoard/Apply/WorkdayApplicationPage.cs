using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.ModelsBuilder;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Represents the page that holds the Workday job application form.
    /// </summary>
    [PublishedModel(ApplyPageHelper.WorkdayApplyAlias)]
    public sealed class WorkdayApplicationPage : ApplicationPageBase
    {
        public WorkdayApplicationPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public override string FormProvider => ApplicationFormProvider.Workday.ToString();

        ///<summary>
        /// Languages Heading: Section heading
        ///</summary>
        public string LanguagesHeading => this.Value<string>("languagesHeading", fallback: Fallback.ToDefaultLanguage) ?? "Languages";

        ///<summary>
        /// Languages Copy
        ///</summary>
        [ImplementPropertyType("languagesCopy")]
        public IHtmlEncodedString? LanguagesCopy => this.Value<IHtmlEncodedString>("languagesCopy", fallback: Fallback.ToDefaultLanguage);

        ///<summary>
        /// Show languages
        ///</summary>
        public bool ShowLanguages => this.Value<bool>("showLanguages", fallback: Fallback.ToDefaultLanguage, defaultValue: true);

        ///<summary>
        /// Skills Heading: The section heading
        ///</summary>
        public string SkillsHeading => this.Value<string>("skillsHeading", fallback: Fallback.ToDefaultLanguage) ?? "Skills";

        ///<summary>
        /// Skills Copy: Optional intro copy
        ///</summary>
        public IHtmlEncodedString? SkillsCopy => this.Value<IHtmlEncodedString>("skillsCopy", fallback: Fallback.ToDefaultLanguage);

        ///<summary>
        /// Show Skills: Tick to enable this section
        ///</summary>
        public bool ShowSkill => this.Value<bool>("showSkills", fallback: Fallback.ToDefaultLanguage, defaultValue: true);

        /// <summary>
        /// We always enable but can conditionally disable based on config
        /// </summary>
        public override bool ShowVoluntaryDisclosures => true;

    }
}