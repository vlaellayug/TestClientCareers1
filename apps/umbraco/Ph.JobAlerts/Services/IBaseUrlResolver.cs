namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Which source <see cref="IBaseUrlResolver"/> picked the URL from. Surfaced on the back-office dashboard so
    /// operators can see whether the explicit config, Umbraco's app URL, a domain assignment, or the home page
    /// resolved the URL — without having to read the logs.
    /// </summary>
    public enum BaseUrlSource
    {
        /// <summary>No source produced a usable URL.</summary>
        None = 0,

        /// <summary>JobAlerts-specific <c>PhCreative:JobAlerts:SiteBaseUrl</c>.</summary>
        JobAlertsSiteBaseUrl = 1,

        /// <summary>Umbraco's <c>Umbraco:CMS:WebRouting:UmbracoApplicationUrl</c>.</summary>
        UmbracoApplicationUrl = 2,

        /// <summary>First non-wildcard domain assigned to the home page node.</summary>
        UmbracoDomain = 3,

        /// <summary>Home page's <c>UrlMode.Absolute</c> URL — last-resort fallback.</summary>
        HomePageUrl = 4
    }

    /// <summary>
    /// Resolves the absolute base URL used to construct email links when the cycle runs outside an HTTP request
    /// (i.e. from the recurring background job). Tries, in order:
    /// <list type="number">
    ///   <item><description>The explicit <see cref="JobAlertConfig.SiteBaseUrl"/> if set.</description></item>
    ///   <item><description>Umbraco's <c>WebRoutingSettings.UmbracoApplicationUrl</c>.</description></item>
    ///   <item><description>The first published Umbraco domain assigned to the home page node.</description></item>
    ///   <item><description>The home page's <c>UrlMode.Absolute</c> URL.</description></item>
    /// </list>
    /// Returns <c>null</c> if no source produces a parseable absolute URL.
    /// </summary>
    public interface IBaseUrlResolver
    {
        /// <summary>
        /// Resolves the base URL or returns <c>null</c> if none of the sources yield a valid absolute URI.
        /// </summary>
        Uri? Resolve();

        /// <summary>
        /// Resolves the base URL and reports which source it came from. Used by the back-office dashboard.
        /// </summary>
        (Uri? Url, BaseUrlSource Source) ResolveWithSource();
    }
}
