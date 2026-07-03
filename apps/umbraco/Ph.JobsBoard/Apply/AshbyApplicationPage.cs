using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Represents the page that holds the Ashby job application form.
    /// </summary>
    [PublishedModel(ApplyPageHelper.AshbyApplyAlias)]
    public sealed class AshbyApplicationPage : ApplicationPageBase
    {
        public AshbyApplicationPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public override string FormProvider => ApplicationFormProvider.Ashby.ToString();

        /// <summary>
        /// Gets the default Ashby tracking source name
        /// </summary>
        public override string Source => this.Value<string>("sourceName", fallback: Fallback.To(Fallback.Language | Fallback.DefaultValue), defaultValue: "Happydance") ?? "Happydance";
    }
}
