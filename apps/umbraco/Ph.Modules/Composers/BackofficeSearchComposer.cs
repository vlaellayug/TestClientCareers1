using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Examine;
using Umbraco.Cms.Infrastructure.Search;

namespace Ph.Modules.Composers
{
    /// <summary>
    /// Adds custom fields to the back office Examine search (CTRL+SPACE)
    /// </summary>
    public sealed class CustomUmbracoTreeSearcherFields : UmbracoTreeSearcherFields, IUmbracoTreeSearcherFields
    {
        public CustomUmbracoTreeSearcherFields(ILocalizationService localizationService) : base(localizationService)
        {
        }

        //Adding custom field to search in document types
        public new IEnumerable<string> GetBackOfficeDocumentFields()
        {
            return new List<string>(base.GetBackOfficeDocumentFields()) { "heading" };
        }

        //Adding custom field to search in media
        public new IEnumerable<string> GetBackOfficeMediaFields()
        {
            return new List<string>(base.GetBackOfficeMediaFields()) { "altText" };
        }
    }

    /// <summary>
    /// Registers the custom fields for searching
    /// </summary>
    public class BackofficeSearchComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddUnique<IUmbracoTreeSearcherFields, CustomUmbracoTreeSearcherFields>();
        }
    }

}
