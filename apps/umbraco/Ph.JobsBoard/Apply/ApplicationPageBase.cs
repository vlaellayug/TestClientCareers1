using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Represents the base page that holds the job application form
    /// </summary>
    /// <remarks>
    /// This contains common properties applicable to all application form pages
    /// </remarks>
    public abstract class ApplicationPageBase : StandardContentWithBlocksModelBase, IHasBodyText
    {
        public ApplicationPageBase(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        /// <summary>
        /// Gets the main body rich-text content
        /// </summary>
        public RichTextValue? BodyText => this.GetRichText("bodyText");

        public virtual string FormProvider { get; internal set; } = ApplicationFormProvider.None.ToString();

        /// <summary>
        /// Gets the application completed page that is shown after a successful application
        /// </summary>
        [AllowNull]
        [JsonIgnore]
        public ApplicationCompletedPage SuccessPage { get; set; }

        [AllowNull]
        public ApiContent SuccessPageContent { get; set; }

        /// <summary>
        /// Gets whether an application completed page has been set
        /// </summary>
        [MemberNotNullWhen(true, nameof(SuccessPage))]
        public bool HasSuccessPage => SuccessPage != null;

        /// <summary>
        /// Gets the override value for the application source, if set
        /// </summary>
        public virtual string? Source => this.Value<string>("source", fallback: Fallback.ToDefaultLanguage);

        #region Errors

        [Required]
        public virtual string JobNotFoundHeading => this.Value<string>("jobNotFoundHeading", fallback: Fallback.ToDefaultLanguage) ?? "Job Not Found";

        [Required]
        public virtual IHtmlEncodedString JobNotFoundErrorMessage => this.Value<IHtmlEncodedString>("jobNotFoundError", fallback: Fallback.ToDefaultLanguage) ?? EmptyHtmlEncodedString.Value;

        #endregion Errors

        #region Common Form Sections

        // Candidate Information

        public virtual string CandidateHeading => this.Value<string>("candidateHeading", fallback: Fallback.ToDefaultLanguage) ?? "Your Personal Information";

        public virtual IHtmlEncodedString? CandidateCopy => this.Value<IHtmlEncodedString>("candidateCopy", fallback: Fallback.ToDefaultLanguage);

        // CV / Résumé

        public virtual string CvHeading => this.Value<string>("cvHeading", fallback: Fallback.ToDefaultLanguage) ?? "Your CV or Résumé";

        public virtual IHtmlEncodedString? CvCopy => this.Value<IHtmlEncodedString>("cvCopy", fallback: Fallback.ToDefaultLanguage);

        // Screening Questions

        public virtual string ScreeningHeading => this.Value<string>("screeningHeading", fallback: Fallback.ToDefaultLanguage) ?? "Application Questions";

        public virtual IHtmlEncodedString? ScreeningCopy => this.Value<IHtmlEncodedString>("screeningCopy", fallback: Fallback.ToDefaultLanguage);

        // Social Links

        public string SocialLinksHeading => this.Value<string>("socialLinksHeading", fallback: Fallback.ToDefaultLanguage) ?? "Social Links";

        public virtual IHtmlEncodedString? SocialLinksCopy => this.Value<IHtmlEncodedString>("socialLinksCopy", fallback: Fallback.ToDefaultLanguage);

        public virtual bool ShowSocialLinks => this.Value<bool>("showSocialLinks", fallback: Fallback.ToDefaultLanguage);

        // Voluntary Disclosures

        public virtual string VoluntaryDisclosuresHeading => this.Value<string>("voluntaryDisclosuresHeading", fallback: Fallback.ToDefaultLanguage) ?? "Voluntary Disclosures";

        public virtual IHtmlEncodedString? VoluntaryDisclosuresCopy => this.Value<IHtmlEncodedString>("voluntaryDisclosuresCopy", fallback: Fallback.ToDefaultLanguage);

        public virtual bool ShowVoluntaryDisclosures => this.Value<bool>("showVoluntaryDisclosures", fallback: Fallback.ToDefaultLanguage, defaultValue: true);

        // Data Protection

        public virtual bool ShowDataProtectionSection => this.Value<bool>("showDataProtection", fallback: Fallback.ToDefaultLanguage);

        public virtual string DataProtectionHeading => this.Value<string>("dataProtectionHeading", fallback: Fallback.ToDefaultLanguage) ?? "Data Protection";

        public virtual IHtmlEncodedString? DataProtectionCopy => this.Value<IHtmlEncodedString>("dataProtectionCopy", fallback: Fallback.ToDefaultLanguage);

        public virtual string DataProtectionConsentLabel => this.Value<string>("consentLabel", fallback: Fallback.ToDefaultLanguage) ?? "I agree to my personal data being stored";

        ///<summary>
        /// Education Heading: Section heading
        ///</summary>
        public virtual string EducationHeading => this.Value<string>("educationHeading", fallback: Fallback.To(Fallback.Language, Fallback.DefaultValue), defaultValue: "Education History") ?? "Education History";

        ///<summary>
        /// Education Copy: Optional intro copy
        ///</summary>
        public virtual IHtmlEncodedString? EducationCopy => this.Value<IHtmlEncodedString>("educationCopy", fallback: Fallback.ToDefaultLanguage);

        ///<summary>
        /// Show Education: Tick to enable this section
        ///</summary>
        public virtual bool ShowEducation => this.Value<bool>("showEducation", fallback: Fallback.ToDefaultLanguage, defaultValue: true);

        ///<summary>
        /// Employment / Work Experience Heading: The section heading
        ///</summary>
        public virtual string EmploymentHeading => this.Value<string>("employmentHeading", fallback: Fallback.To(Fallback.Language, Fallback.DefaultValue), defaultValue: "Employment History") ?? "Employment History";

        ///<summary>
        /// Employment / Work Experience Copy: Optional intro copy
        ///</summary>
        public virtual IHtmlEncodedString? EmploymentCopy => this.Value<IHtmlEncodedString>("employmentCopy", fallback: Fallback.ToDefaultLanguage);

        ///<summary>
        /// Show Emoployment / Work Experience: Tick to enable this section
        ///</summary>
        public virtual bool ShowEmployment => this.Value<bool>("showEmployment", fallback: Fallback.ToDefaultLanguage, defaultValue: true);

        // CRM Consent

        /// <summary>
        /// Message asking candidate to consent to their data being stored in CRM
        /// </summary>
        public virtual IHtmlEncodedString? CrmConsentMessage => this.Value<IHtmlEncodedString>("crmConsentMessage", fallback: Fallback.ToDefaultLanguage);

        ///<summary>
        /// Already Applied Alert: Short alert shown when candidate has already applied
        ///</summary>
        public virtual string? AlreadyAppliedAlert => this.Value<string>("alreadyAppliedAlert", fallback: Fallback.ToDefaultLanguage)
            ?? "You've already applied for this job";

        ///<summary>
        /// Already Applied Copy: Text shown when candidate has already applied to this job
        ///</summary>
        public virtual IHtmlEncodedString? AlreadyAppliedCopy => this.Value<IHtmlEncodedString>("alreadyAppliedCopy", fallback: Fallback.ToDefaultLanguage)
            ?? new HtmlEncodedString("<p>Our records show that you have already submitted an application for this role.</p>");

        #endregion Form Sections
    }
}
