using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Routing;

namespace Ph.Modules.Test
{
    /// <summary>
    /// Registers the "test" and "examples" content finders
    /// </summary>
    public sealed class ContentFinderComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.ContentFinders().InsertBefore<ContentFinderByUrl, TestContentFinder>();
        }
    }
}
