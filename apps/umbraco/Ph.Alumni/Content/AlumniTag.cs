using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Alumni.Content;

/// <summary>
/// One alumni interest/skill tag. The node's <see cref="IPublishedContent.Name"/>
/// is the tag label, authored per-culture (the doc type varies by culture).
/// There are no custom properties — the label is the only payload.
/// </summary>
public sealed class AlumniTag : StandardContentModelBase
{
    public AlumniTag(IPublishedContent content, IPublishedValueFallback publishedValueFallback)
        : base(content, publishedValueFallback)
    {
    }
}
