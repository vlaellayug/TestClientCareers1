using Ph.BasePackage.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Language
{
    public sealed class UmbracoHrefLangService
    {
        private readonly ILanguageSettings languageSettings;

        public UmbracoHrefLangService(ILanguageSettings languageSettings)
        {
            this.languageSettings = languageSettings ?? throw new ArgumentNullException(nameof(languageSettings));
        }

        public IEnumerable<HrefLang> GetHrefLangsFor(IPublishedContent content)
        {
            if (content == null || content.Cultures.Count < 1)
            {
                yield break;
            }

            foreach (var culture in content.Cultures)
            {
                string url = content.Url(culture: culture.Key, mode: UrlMode.Absolute);

                if (!string.IsNullOrEmpty(url) && url != "#")
                {
                    if (culture.Key.Equals(languageSettings.DefaultCulture, StringComparison.OrdinalIgnoreCase))
                    {
                        yield return new HrefLang()
                        {
                            Culture = culture.Key,
                            Url = url,
                            IsDefault = true
                        };
                    }
                    else
                    {
                        yield return new HrefLang()
                        {
                            Culture = culture.Key,
                            Url = url,
                            IsDefault = false
                        };
                    }
                }
            }
        }
    }
}
