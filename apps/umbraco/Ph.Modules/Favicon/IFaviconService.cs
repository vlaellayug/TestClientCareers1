namespace Ph.Modules.Favicon
{
    /// <summary>
    /// Provides access to the site favicon URL.
    /// </summary>
    public interface IFaviconService
    {
        /// <summary>
        /// Gets the favicon URL from Site Settings. Results are cached and cleared on content publish.
        /// </summary>
        /// <returns>The favicon URL, or null if not configured.</returns>
        string? GetFaviconUrl();
    }
}
