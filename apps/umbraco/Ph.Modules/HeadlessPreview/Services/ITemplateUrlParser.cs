using Ph.Modules.HeadlessPreview.Models;

namespace Ph.Modules.HeadlessPreview.Services
{
    /// <summary>
    /// Parses template URLs by replacing placeholders with actual values.
    /// </summary>
    public interface ITemplateUrlParser
    {
        /// <summary>
        /// Parses the template URL by replacing placeholders with actual values.
        /// Also generates and inserts a JWT token for the {token} placeholder.
        /// </summary>
        /// <param name="templateUrl">The URL template with placeholders.</param>
        /// <param name="hostname">The hostname value to replace {hostname}.</param>
        /// <param name="slug">The slug/path value to replace {slug}.</param>
        /// <returns>The fully resolved preview URL.</returns>
        string Parse(string templateUrl, string hostname, string slug);

        /// <summary>
        /// Extracts the placeholders present in the template URL.
        /// Used to determine which values need to be resolved.
        /// </summary>
        /// <param name="templateUrl">The URL template to analyze.</param>
        /// <returns>Array of placeholders found in the template.</returns>
        TemplateUrlPlaceHolder[] GetPlaceHolders(string templateUrl);
    }
}
