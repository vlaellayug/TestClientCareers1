using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Represents the page that holds the iCIMS job application form.
    /// </summary>
    [PublishedModel(ApplyPageHelper.IcimsApplyAlias)]
    public sealed class IcimsApplicationPage : ApplicationPageBase
    {
        public IcimsApplicationPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public override string FormProvider => ApplicationFormProvider.Icims.ToString();

        // Visa Information

        public string VisaHeading => this.Value<string>("visaHeading", fallback: Fallback.ToDefaultLanguage) ?? "US Visa (H-1B/OPT/TN)";

        public IHtmlEncodedString? VisaCopy => this.Value<IHtmlEncodedString>("visaCopy", fallback: Fallback.ToDefaultLanguage);

        // Brazil Information

        public string BrazilHeading => this.Value<string>("brazilHeading", fallback: Fallback.ToDefaultLanguage) ?? "Brazil Intern";

        public IHtmlEncodedString? BrazilCopy => this.Value<IHtmlEncodedString>("brazilCopy", fallback: Fallback.ToDefaultLanguage);
    }
}
