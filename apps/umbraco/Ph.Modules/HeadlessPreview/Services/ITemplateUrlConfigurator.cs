namespace Ph.Modules.HeadlessPreview.Services
{
    /// <summary>
    /// Configures the template URL pattern for headless preview.
    /// Implement this interface to customize the preview URL format.
    /// </summary>
    public interface ITemplateUrlConfigurator
    {
        /// <summary>
        /// Returns the template URL with placeholders for dynamic values.
        /// Supported placeholders: {hostname}, {slug}, {token}
        /// </summary>
        /// <example>
        /// Example return value: "https://{hostname}{slug}/preview?token={token}"
        /// </example>
        /// <returns>The URL template string.</returns>
        string Configure();
    }
}
