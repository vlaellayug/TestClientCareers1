using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Alumni.Content;

/// <summary>
/// Landing page for the alumni section, backed by the <c>alumniHomePage</c>
/// document type. Hosts the alumni programme's marketing copy at /alumni and
/// is the parent of the Activate, Request Access, Login, and Historical Teams
/// pages.
///
/// Editorial fields come entirely from the <c>mastSimple</c>, <c>pageProperties</c>,
/// and <c>sEOSettings</c> compositions; this doc type adds no own properties.
/// Doc type varies by culture.
/// </summary>
public sealed class AlumniHomePage : StandardContentModelBase
{
    public AlumniHomePage(IPublishedContent content, IPublishedValueFallback publishedValueFallback)
        : base(content, publishedValueFallback)
    {
    }
}
