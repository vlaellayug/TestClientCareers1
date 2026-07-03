using Microsoft.AspNetCore.Html;
using Ph.Modules;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Alumni.Content;

/// <summary>
/// Editor-managed copy for the front-end Alumni login page, backed by the
/// <c>alumniLoginPage</c> document type. The page hosts the alumni sign-in
/// form; this model exposes its strongly-typed fields to the Content API.
///
/// Mast / page-meta / SEO fields come from the <c>mastSimple</c>,
/// <c>pageProperties</c>, and <c>sEOSettings</c> compositions. Doc type
/// varies by culture; editorial fields fall back to the default language
/// when a translation is missing.
/// </summary>
public sealed class AlumniLoginPage : StandardContentModelBase
{
    public AlumniLoginPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback)
        : base(content, publishedValueFallback)
    {
    }

    public IHtmlEncodedString? SupportingCopy
        => this.Value<IHtmlEncodedString>("supportingCopy", fallback: Fallback.ToLanguage);

    /// <summary>
    /// Picked link to the alumni request-access page. Surfaced to the front-end
    /// as a CTA for users who don't yet have an account. Multi URL Picker
    /// returns an <see cref="IEnumerable{Link}"/>; we keep just the first entry
    /// since the editor only picks one.
    /// </summary>
    public Link? RequestAccessLink
        => this.Value<IEnumerable<Link>>("requestAccessLink", fallback: Fallback.ToLanguage)?.FirstOrDefault();
}
