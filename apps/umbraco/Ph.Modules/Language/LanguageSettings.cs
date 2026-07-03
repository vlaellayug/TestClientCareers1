using Umbraco.Cms.Core.Services;

namespace Ph.Modules.Language
{
    /// <summary>
    /// Gets the language settings
    /// </summary>
    public sealed class LanguageSettings : ILanguageSettings
    {
        public LanguageSettings(ILocalizationService localizationService)
        {
            this.DefaultCulture = localizationService.GetDefaultLanguageIsoCode();
            this.IsMultiCulture = localizationService.GetAllLanguages().Count() > 1;
        }

        /// <summary>
        /// Gets the default culture ISO code
        /// </summary>
        public string DefaultCulture { get; private set; }

        /// <summary>
        /// Gets whether the site has muliple cultures (or not)
        /// </summary>
        public bool IsMultiCulture { get; private set; }
    }
}
