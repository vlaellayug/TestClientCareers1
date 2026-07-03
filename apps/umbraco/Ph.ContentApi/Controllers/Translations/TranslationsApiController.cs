using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Ph.ContentApi.Contracts.Extensions;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Ph.ContentApi.Controllers.Translations
{
    /// <summary>
    /// Provides translation data including languages, dictionaries, and domain mappings.
    /// </summary>
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.Translations)]
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("translations")]
    public class TranslationsApiController : ApiControllerBase
    {
        private const string TranslationsCacheKey = "Translations.Items";
        private const int CacheMinutes = 30;

        private readonly ILocalizationService localizationService;
        private readonly IDomainService domainService;
        private readonly ILogger<TranslationsApiController> logger;
        private readonly AppCaches appCaches;

        public TranslationsApiController(IHttpContextAccessor httpContextAccessor, ILocalizationService localizationService, IDomainService domainService, ILogger<TranslationsApiController> logger, AppCaches appCaches)
            : base(httpContextAccessor)
        {
            this.localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
            this.domainService = domainService ?? throw new ArgumentNullException(nameof(domainService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.appCaches = appCaches ?? throw new ArgumentNullException(nameof(appCaches));
        }

        /// <summary>
        /// Gets all translation data including languages, domains, and dictionary items.
        /// </summary>
        [HttpGet("items")]
        [ProducesResponseType(typeof(TranslationApiResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetList()
        {
            try
            {
                var response = appCaches.RuntimeCache.GetUmbracoCacheItem(
                    TranslationsCacheKey,
                    () => BuildTranslationResponse(),
                    CacheMinutes);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return InternalError(this.logger, ex, "translation data retrieval");
            }
        }

        private TranslationApiResponse BuildTranslationResponse()
        {
            var languages = localizationService.GetAllLanguages();
            var rootDictionaryItems = localizationService.GetRootDictionaryItems().ToList();

            return new TranslationApiResponse
            {
                Hostnames = GetHostnames(languages),
                Languages = languages.Select(x => x.IsoCode),
                Dictionaries = GetDictionaryItems(rootDictionaryItems, isRoot: true, parentItemKey: null)
            };
        }

        /// <summary>
        /// Projects dictionary items to the wire shape. Root items are camel-cased for
        /// the JSON consumer. Nested items whose <c>ItemKey</c> starts with the parent's
        /// <c>ItemKey + "."</c> emit only the trailing segment, so a dotted naming
        /// convention like <c>alumni.form.email</c> produces a nested
        /// <c>{ alumni: { form: { email } } }</c> structure for the front-end. Nested
        /// items that do not follow that convention pass through with their full
        /// <c>ItemKey</c> so legacy single-name nested items keep working.
        /// </summary>
        private List<TranslationApiDictionaryItem> GetDictionaryItems(List<IDictionaryItem>? items, bool isRoot, string? parentItemKey)
        {
            if (items == null || items.Count == 0)
                return [];

            var result = new List<TranslationApiDictionaryItem>(items.Count);

            foreach (var item in items.OrderBy(x => x.ItemKey))
            {
                try
                {
                    var children = localizationService.GetDictionaryItemChildren(item.Key).ToList();

                    string name;
                    if (isRoot)
                    {
                        name = item.ItemKey.Replace(" ", "").ToCamelCase();
                    }
                    else if (!string.IsNullOrEmpty(parentItemKey) && item.ItemKey.StartsWith(parentItemKey + "."))
                    {
                        name = item.ItemKey.Substring(parentItemKey.Length + 1);
                    }
                    else
                    {
                        name = item.ItemKey;
                    }

                    result.Add(new TranslationApiDictionaryItem
                    {
                        Name = name,
                        Items = item.Translations.OrderBy(x => x.LanguageIsoCode).ToDictionary(t => t.LanguageIsoCode, t => (object)t.Value),
                        Translations = GetDictionaryItems(children, isRoot: false, parentItemKey: item.ItemKey)
                    });
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to process dictionary item '{Key}'", item.ItemKey);
                    continue;
                }
            }

            return result;
        }

        private IEnumerable<HostnameItem> GetHostnames(IEnumerable<ILanguage>? languages)
        {
            try
            {
                var domains = domainService.GetAll(true);
                if (domains == null || !domains.Any())
                    return [];

                return domains.Select(domain => CreateHostnameItem(domain, languages ?? []))
                    .WhereNotNull();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to get hostnames");
                return [];
            }
        }

        private static HostnameItem? CreateHostnameItem(IDomain domain, IEnumerable<ILanguage> languages)
        {
            if (domain == null || string.IsNullOrWhiteSpace(domain.DomainName))
                return null;

            var language = languages.FirstOrDefault(lang => lang.IsoCode == domain.LanguageIsoCode);

            return new HostnameItem
            {
                Domain = domain.DomainName.Trim('/'),
                IsoCode = domain.LanguageIsoCode ?? string.Empty,
                IsDefault = language?.IsDefault ?? false,
                Fallback = language?.FallbackIsoCode
            };
        }
    }
}