using Microsoft.AspNetCore.Html;
using Ph.ContentApi.Contracts.Extensions;
using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Alumni.Content;

/// <summary>
/// Editor-managed copy for the front-end Alumni request-access page, backed by
/// the <c>alumniRequestAccessPage</c> document type. The page hosts the public
/// access-request form; this model exposes its strongly-typed fields to the
/// Content API.
///
/// Doc type varies by culture. All editorial fields fall back to the default
/// language when a translation is missing.
/// </summary>
public sealed class AlumniRequestAccessPage : StandardContentModelBase
{
    public AlumniRequestAccessPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback)
        : base(content, publishedValueFallback)
    {
    }

    public string Hero
        => this.Value<string>("hero", fallback: Fallback.ToLanguage) ?? string.Empty;

    public IHtmlEncodedString? SupportingCopy
        => this.Value<IHtmlEncodedString>("supportingCopy", fallback: Fallback.ToLanguage);

    public IHtmlEncodedString? SuccessMessage
        => this.Value<IHtmlEncodedString>("successMessage", fallback: Fallback.ToLanguage);
}
