using Ph.Import.Core.Models;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Represents a service that can clean-up HTML
    /// </summary>
    public interface IHtmlCleaner
    {
        /// <summary>
        /// Cleans up the given HTML
        /// </summary>
        /// <param name="html">The HTML to clean</param>
        /// <param name="options">The cleaning options. If none set, uses defaults.</param>
        /// <returns>The cleaned HTML</returns>
        string CleanHtml(string? html, HtmlCleanerOptions? options = null);

        /// <summary>
        /// Gets the current configuration used by the cleaner
        /// </summary>
        public HtmlCleanerOptions Config { get; }
    }
}