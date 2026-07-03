using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Alumni.Content;

/// <summary>
/// Container for the alumni tag taxonomy. Lives under the <c>alumniSettings</c>
/// node. Invariant (Variations=Nothing) — individual <see cref="AlumniTag"/>
/// children carry the per-culture labels. Exposes its children so callers can
/// enumerate the full tag list in one read.
/// </summary>
public sealed class AlumniTagFolder : StandardContentModelBase
{
    public AlumniTagFolder(IPublishedContent content, IPublishedValueFallback publishedValueFallback)
        : base(content, publishedValueFallback)
    {
    }

    /// <summary>
    /// All published tag nodes under this folder, in tree order. Returns an
    /// empty enumerable if no tags have been authored yet.
    /// </summary>
    public IEnumerable<AlumniTag> Tags
        => this.Children?.OfType<AlumniTag>() ?? Enumerable.Empty<AlumniTag>();
}
