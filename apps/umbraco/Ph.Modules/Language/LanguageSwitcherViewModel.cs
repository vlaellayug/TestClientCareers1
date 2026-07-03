namespace Ph.Modules.Language
{
    /// <summary>
    /// Represents the languages list invoked
    /// </summary>
    public sealed class LanguageSwitcherViewModel
    {
        /// <summary>
        /// Gets the list of all languages
        /// </summary>
        public List<CultureUrl> Languages { get; internal set; } = [];

        /// <summary>
        /// Gets the selected language
        /// </summary>
        public CultureUrl? Selected { get; internal set; }

        /// <summary>
        /// Gets the current culture code
        /// </summary>
        public string Culture { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets the current language title
        /// </summary>
        public string CurrentTitle { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets the current language name
        /// </summary>
        public string CurrentName { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets whether the language switcher is visible
        /// </summary>
        public bool Visible { get; internal set; }
    }
}
