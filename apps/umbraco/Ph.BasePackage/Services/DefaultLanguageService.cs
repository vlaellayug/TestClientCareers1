using System.Globalization;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Used to fetch default language options effeciently
    /// </summary>
    public class DefaultLanguageService : IDefaultLanguageService
    {
        private readonly AppCaches appCaches;
        private readonly Lazy<ILocalizationService> localizationService;
        private readonly Lazy<IVariationContextAccessor> variationContextAccessor;
        private VariationContext? _defaultVariationContext;

        public const string CacheKeyPrefix = "Ph.Lang";

        public DefaultLanguageService(AppCaches appCaches, Lazy<ILocalizationService> localizationService, Lazy<IVariationContextAccessor> variationContextAccessor)
        {
            this.appCaches = appCaches;
            this.localizationService = localizationService;
            this.variationContextAccessor = variationContextAccessor;
        }

        public HashSet<string> GetConfiguredLanguageCodes()
        {
            return appCaches.RuntimeCache.GetCacheItem($"{CacheKeyPrefix}:DefaultLangs", () =>
            {
                var codes = localizationService.Value.GetAllLanguages().Select(x => x.IsoCode);
                return new HashSet<string>(codes, StringComparer.OrdinalIgnoreCase);
            }, TimeSpan.FromHours(1))!;
        }

        public bool SiteHasLanguageConfigured(string? culture)
        {
            if (string.IsNullOrEmpty(culture)) return false;

            return GetConfiguredLanguageCodes().Contains(culture);
        }

        public string GetDefaultLanguageIsoCode()
        {
            return appCaches.RuntimeCache.GetCacheItem($"{CacheKeyPrefix}:DefaultIsoCode", () =>
            {
                return localizationService.Value.GetDefaultLanguageIsoCode();
            },
            TimeSpan.FromHours(1))!;
        }

        public VariationContext GetDefaultVariationContext()
        {
            var defaultLanguage = GetDefaultLanguageIsoCode();

            // Capture the current reference to a local variable to avoid 
            // "null reference" issues if another thread calls ClearCache() mid-execution
            var context = _defaultVariationContext;

            if (context == null || context.Culture != defaultLanguage)
            {
                context = new VariationContext(defaultLanguage);
                _defaultVariationContext = context;
            }

            return context;
        }

        public string SetCultureOrDefault(string? acceptLanguage)
        {
            var parsedCulture = GetCultureFromHeaderOrDefault(acceptLanguage);
            var defaultContext = GetDefaultVariationContext();

            // If it matches the culture we already have cached in the VariationContext instance
            if (parsedCulture.Equals(defaultContext.Culture, StringComparison.OrdinalIgnoreCase))
            {
                variationContextAccessor.Value.VariationContext = defaultContext;
                return defaultContext.Culture;
            }

            variationContextAccessor.Value.VariationContext = new VariationContext(parsedCulture);
            return parsedCulture;
        }

        public string GetCultureFromHeaderOrDefault(string? acceptLanguage)
        {
            var defaultCulture = GetDefaultVariationContext().Culture;

            if (string.IsNullOrWhiteSpace(acceptLanguage))
                return defaultCulture;

            var supported = GetConfiguredLanguageCodes();
            if (supported.Count == 0)
                return defaultCulture;

            // Fast-Path Optimization
            if (acceptLanguage.Length == 2 || acceptLanguage.Length == 5 || (!acceptLanguage.Contains(',') && !acceptLanguage.Contains(';')))
            {
                var normalized = acceptLanguage.Trim().Replace('_', '-');

                // TryGetValue allows us to return the correctly-cased version from config
                if (supported.TryGetValue(normalized, out var quickMatch))
                    return quickMatch;
            }

            // Full Language Negotiation Path
            var preferred = ParsePreferredAcceptLanguages(acceptLanguage);
            if (preferred.Length == 0)
                return defaultCulture;

            foreach (var tag in preferred)
            {
                // A. Try exact match
                if (supported.TryGetValue(tag, out var exactMatch))
                    return exactMatch;

                // B. Progressive base match (zh-Hant-HK -> zh-Hant -> zh)
                var current = tag;
                while (true)
                {
                    var dash = current.LastIndexOf('-');
                    if (dash <= 0) break;

                    current = current[..dash];

                    if (supported.TryGetValue(current, out var baseMatch))
                        return baseMatch;
                }

                // C. Base-to-region fallback
                if (!tag.Contains('-', StringComparison.Ordinal))
                {
                    var prefix = tag + "-";
                    // We still have to iterate for a prefix match, but it's rare
                    var anyRegional = supported.FirstOrDefault(s =>
                        s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

                    if (anyRegional is not null)
                        return anyRegional;
                }
            }

            return defaultCulture;
        }

        public static string[] ParsePreferredAcceptLanguages(string acceptLanguage)
        {
            if (string.IsNullOrWhiteSpace(acceptLanguage))
                return [];

            // Parse header entries with index to preserve order for equal q
            return acceptLanguage
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select((raw, index) =>
                {
                    var parts = raw.Trim()
                        .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

                    var tag = parts[0].Replace('_', '-'); // normalize legacy variants
                    var q = 1.0;

                    var qPart = parts.Skip(1)
                        .FirstOrDefault(p => p.StartsWith("q=", StringComparison.OrdinalIgnoreCase));

                    if (qPart is not null)
                    {
                        var qValue = qPart[2..].Trim();
                        if (double.TryParse(qValue, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed))
                            q = Math.Clamp(parsed, 0.0, 1.0);
                    }

                    return (Tag: tag, Q: q, Index: index);
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.Tag))
                .Where(x => x.Tag != "*")
                .Where(x => x.Q > 0) // q=0 means "not acceptable"
                .OrderByDescending(x => x.Q)
                .ThenBy(x => x.Index)
                .Select(x => x.Tag)
                .ToArray();
        }

        public void ClearCache()
        {
            appCaches.RuntimeCache.ClearByKey(CacheKeyPrefix);
            _defaultVariationContext = null;
        }
    }
}
