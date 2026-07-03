namespace Ph.Modules.Language
{
    /// <summary>
    /// Represents language settings for multi-language sites
    /// </summary>
    public interface ILanguageSettings
    {
        /// <summary>
        /// Gets the default culture ISO code
        /// </summary>
        string DefaultCulture { get; }

        /// <summary>
        /// Gets whether multiple cultures (languages) are defined for this site
        /// </summary>
        bool IsMultiCulture { get; }
    }
}