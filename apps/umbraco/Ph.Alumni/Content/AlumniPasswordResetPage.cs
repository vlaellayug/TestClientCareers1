using Ph.Modules;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Alumni.Content;

/// <summary>
/// Editor-managed copy for the front-end alumni password-reset landing
/// page, backed by the <c>alumniPasswordResetPage</c> document type. The
/// page is consumed by the headless front-end; this model exposes its
/// strongly-typed fields to the Content API.
///
/// Doc type varies by culture. All editorial fields fall back to the
/// default language when a translation is missing.
/// </summary>
public sealed class AlumniPasswordResetPage : StandardContentModelBase
{
    public AlumniPasswordResetPage(IPublishedContent content, IPublishedValueFallback publishedValueFallback)
        : base(content, publishedValueFallback)
    {
    }

    // ----- Result states tab -----

    public string SuccessHeading
        => this.Value<string>("successHeading", fallback: Fallback.ToLanguage) ?? string.Empty;

    public IHtmlEncodedString? SuccessContent
        => this.Value<IHtmlEncodedString>("successContent", fallback: Fallback.ToLanguage);

    public string ExpiredHeading
        => this.Value<string>("expiredHeading", fallback: Fallback.ToLanguage) ?? string.Empty;

    public IHtmlEncodedString? ExpiredContent
        => this.Value<IHtmlEncodedString>("expiredContent", fallback: Fallback.ToLanguage);

    public string InvalidHeading
        => this.Value<string>("invalidHeading", fallback: Fallback.ToLanguage) ?? string.Empty;

    public IHtmlEncodedString? InvalidContent
        => this.Value<IHtmlEncodedString>("invalidContent", fallback: Fallback.ToLanguage);
}
