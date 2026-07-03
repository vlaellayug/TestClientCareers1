using Microsoft.AspNetCore.Html;
using Ph.ContentApi.Contracts.Extensions;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Alumni.Content;

/// <summary>
/// Editor-managed copy for the front-end Alumni profile page, backed by the
/// <c>alumniProfilePage</c> document type. Lives at /alumni/profile and is
/// gated by Umbraco's native Restrict Public Access against the
/// "Alumni Members" group; the front-end fetches and edits the profile via
/// the bearer-authenticated /alumni/profile API.
///
/// Mast and page-meta fields come from the <c>mastSimple</c> and
/// <c>pageProperties</c> compositions. Doc type varies by culture; editorial
/// fields fall back to the default language when a translation is missing.
/// </summary>
public sealed class AlumniProfilePage : StandardContentModelBase
{
    public AlumniProfilePage(IPublishedContent content, IPublishedValueFallback publishedValueFallback)
        : base(content, publishedValueFallback)
    {
    }

    public IHtmlEncodedString? SupportingCopy
        => this.Value<IHtmlEncodedString>("supportingCopy", fallback: Fallback.ToLanguage);
}
