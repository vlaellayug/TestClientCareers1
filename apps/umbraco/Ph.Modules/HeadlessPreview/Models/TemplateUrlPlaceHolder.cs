namespace Ph.Modules.HeadlessPreview.Models
{
    /// <summary>
    /// Placeholders that can be used in the preview URL template.
    /// These are replaced with actual values when generating the preview URL.
    /// </summary>
    public enum TemplateUrlPlaceHolder
    {
        /// <summary>
        /// Replaced with the language/culture prefix from Umbraco's domain configuration (e.g., "/en", "/uk").
        /// Usage in template: {hostname}
        /// </summary>
        Hostname,

        /// <summary>
        /// Replaced with the content's URL path/slug.
        /// Usage in template: {slug}
        /// </summary>
        Slug,

        /// <summary>
        /// Replaced with a JWT token for secure preview authentication.
        /// Usage in template: {token}
        /// </summary>
        Token
    }
}
