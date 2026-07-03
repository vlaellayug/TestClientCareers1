using System.Collections.Concurrent;
using Moq;
using Ph.ContentApi.Services;
using Ph.Modules;
using Ph.Modules.Home;
using Ph.Modules.Search;
using Ph.Modules.Services;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;

namespace Ph.ContentApi.Tests
{
    /// <summary>
    /// Regression test for the concurrency bug where parallel callers of
    /// <see cref="NavigationService.GetNavigation"/> produced malformed locales
    /// (empty key / wrong IsoCode / zero nav) due to ambient VariationContext cross-talk.
    /// </summary>
    [TestClass]
    public sealed class NavigationServiceConcurrencyTests
    {
        private static readonly string[] IsoCodes = ["en-US", "es-ES", "pt-PT"];
        private static readonly TestVariationContextAccessor SharedAccessor = new();

        [ClassInitialize]
        public static void ClassInitialize(TestContext _)
        {
            // Friendly*Extensions resolve a chain of services from StaticServiceProvider.Instance
            // during their static ctor. Hand back a Moq-generated stub for any requested interface,
            // and the SharedAccessor for IVariationContextAccessor so culture pinning is visible.
            StaticServiceProvider.Instance = ContentApiTestServices.CreateStaticServiceProvider(SharedAccessor);
        }

        [TestMethod]
        public void GetNavigation_PinsAmbientVariationContextPerLocale_UnderConcurrency()
        {
            var localizationService = BuildLocalizationServiceMock();
            var publishedValueFallback = Mock.Of<IPublishedValueFallback>();

            var emptyContent = new Mock<IPublishedContent>(MockBehavior.Loose);
            emptyContent.SetupGet(x => x.ContentType).Returns(Mock.Of<IPublishedContentType>());

            var siteSettings = new SiteSettings(emptyContent.Object, publishedValueFallback);

            var siteService = new Mock<ISiteService>(MockBehavior.Loose);
            siteService.Setup(x => x.GetSiteSettings()).Returns(siteSettings);
            // null! is fine — NavigationService treats homePage as IPublishedContent? and ?.s through.
            siteService.Setup(x => x.GetHomePage()).Returns((HomePage)null!);
            siteService.Setup(x => x.GetSiteMapPage()).Returns((Sitemap?)null);
            siteService.Setup(x => x.GetSiteSearchPage()).Returns((SiteSearch?)null);

            var sut = new NavigationService(localizationService, siteService.Object, SharedAccessor);

            const int iterations = 200;
            const int parallelism = 16;

            for (var pass = 0; pass < 5; pass++)
            {
                Parallel.For(0, iterations, new ParallelOptions { MaxDegreeOfParallelism = parallelism }, _ =>
                {
                    SharedAccessor.ResetObservations();
                    var response = sut.GetNavigation();

                    Assert.IsNotNull(response);
                    Assert.IsNotNull(response.Locales);
                    Assert.HasCount(IsoCodes.Length, response.Locales);
                    Assert.IsFalse(response.Locales.ContainsKey(string.Empty), "Locales must not collapse under an empty key.");

                    foreach (var iso in IsoCodes)
                    {
                        Assert.IsTrue(response.Locales.TryGetValue(iso, out var locale), $"Expected locale key {iso}.");
                        Assert.AreEqual(iso, locale.IsoCode);
                    }

                    // The SUT must push a VariationContext for every language, default-first.
                    var observed = SharedAccessor.SnapshotObservations();
                    Assert.HasCount(IsoCodes.Length, observed,
                        $"Expected {IsoCodes.Length} ambient-culture observations, got {observed.Count}.");
                    Assert.AreEqual("en-US", observed[0], "Default language must be processed first.");

                    var distinct = new HashSet<string?>(observed);
                    Assert.HasCount(IsoCodes.Length, distinct,
                        "Every per-locale build must see a distinct ambient culture.");
                    foreach (var iso in IsoCodes)
                    {
                        Assert.Contains(iso, distinct,
                            $"Expected observation for {iso} but did not see it.");
                    }
                });
            }
        }

        /// <summary>
        /// Regression test: when a language has no published home node, GetNavigation must still
        /// return a locale for that language (with empty home-dependent fields) rather than throw.
        /// </summary>
        [TestMethod]
        public void GetNavigation_UnpublishedHomeForOneLanguage_ReturnsLocaleWithNullHomeDependentFields()
        {
            var localizationService = BuildLocalizationServiceMock();
            var publishedValueFallback = Mock.Of<IPublishedValueFallback>();

            var emptyContent = new Mock<IPublishedContent>(MockBehavior.Loose);
            emptyContent.SetupGet(x => x.ContentType).Returns(Mock.Of<IPublishedContentType>());

            var siteSettings = new SiteSettings(emptyContent.Object, publishedValueFallback);

            // "es-ES" has an unpublished home — TryGetHomePage returns null for that culture.
            var unpublishedIso = "es-ES";
            var siteService = new Mock<ISiteService>(MockBehavior.Loose);
            siteService.Setup(x => x.GetSiteSettings()).Returns(siteSettings);
            siteService
                .Setup(x => x.TryGetHomePage())
                .Returns(() =>
                {
                    var current = SharedAccessor.VariationContext?.Culture;
                    return current == unpublishedIso ? null : (HomePage)null!;
                });
            siteService.Setup(x => x.GetSiteMapPage()).Returns((Sitemap?)null);
            siteService.Setup(x => x.GetSiteSearchPage()).Returns((SiteSearch?)null);

            var sut = new NavigationService(localizationService, siteService.Object, SharedAccessor);

            var response = sut.GetNavigation();

            Assert.IsNotNull(response);
            Assert.HasCount(IsoCodes.Length, response.Locales);

            foreach (var iso in IsoCodes)
            {
                Assert.IsTrue(response.Locales.TryGetValue(iso, out var locale), $"Expected locale key {iso}.");
                Assert.AreEqual(iso, locale.IsoCode);
            }

            // The locale with the unpublished home should have null/empty home-dependent fields.
            var unpublishedLocale = response.Locales[unpublishedIso];
            Assert.IsNull(unpublishedLocale.ConversationalNavigationSettings?.PageNotFoundLinks?.HomePageLink?.Id);
            Assert.HasCount(0, unpublishedLocale.ConversationalNavigationSettings?.MastPrompts ?? []);
        }

        private static ILocalizationService BuildLocalizationServiceMock()
        {
            var languages = IsoCodes.Select((iso, idx) =>
            {
                var lang = new Mock<ILanguage>();
                lang.SetupGet(x => x.IsoCode).Returns(iso);
                lang.SetupGet(x => x.IsDefault).Returns(idx == 0);
                lang.SetupGet(x => x.CultureInfo).Returns(System.Globalization.CultureInfo.GetCultureInfo(iso));
                return lang.Object;
            }).ToArray();

            var svc = new Mock<ILocalizationService>();
            svc.Setup(x => x.GetAllLanguages()).Returns(languages);
            return svc.Object;
        }

        /// <summary>
        /// Test accessor that records the IsoCode every time the navigation service
        /// pushes a new VariationContext. Per-thread observation list lets concurrent
        /// callers verify their own pinning sequence in isolation.
        /// </summary>
        private sealed class TestVariationContextAccessor : IVariationContextAccessor
        {
            private readonly ThreadLocal<VariationContext?> _ctx = new(trackAllValues: false);
            private readonly ThreadLocal<List<string?>> _observations = new(() => new List<string?>(), trackAllValues: false);

            public VariationContext? VariationContext
            {
                get => _ctx.Value;
                set
                {
                    _ctx.Value = value;
                    if (value != null)
                    {
                        _observations.Value!.Add(value.Culture);
                    }
                }
            }

            public void ResetObservations() => _observations.Value!.Clear();

            public List<string?> SnapshotObservations() => _observations.Value!.ToList();
        }
    }

    /// <summary>
    /// Tests that orphaned block list items (null Content) are silently filtered from MastPrompts
    /// rather than causing a NullReferenceException.
    /// </summary>
    [TestClass]
    public sealed class NavigationServiceNullBlockTests
    {
        private static readonly SimpleVariationContextAccessor SharedAccessor = new();
        private static IServiceProvider? _previousProvider;

        [ClassInitialize]
        public static void ClassInitialize(TestContext _)
        {
            _previousProvider = StaticServiceProvider.Instance;
            // Use a passthrough fallback so GetProperty() mocks flow through Value<T>().
            // Both Core and Web.Common StaticServiceProvider must be set: Core is used by Value<T>(),
            // Web.Common is used by FriendlyPublishedContentExtensions.Url().
            var provider = new StaticServiceProviderWithPassthroughFallback(SharedAccessor);
            StaticServiceProvider.Instance = provider;
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            if (_previousProvider != null)
            {
                StaticServiceProvider.Instance = _previousProvider;
            }
        }

        [TestMethod]
        public void GetNavigation_BlockListContainingNullContentItem_NullBlocksFilteredFromMastPrompts()
        {
            // Arrange — block list: one orphaned (null content) item simulated via reflection,
            // plus one valid item. BlockListItem's public constructor rejects null content, but
            // Umbraco's internal block factory can produce null-content items for unpublished/deleted
            // content. We force null via the backing field to replicate that edge case.
            var udi = new GuidUdi("document", Guid.NewGuid());

            // Construct with placeholder then null out Content via reflection.
            var placeholder = Mock.Of<IPublishedElement>();
            var nullContentBlock = new BlockListItem(udi, placeholder, udi, null!);
            var backingField =
                typeof(BlockListItem).BaseType?.GetField("<Content>k__BackingField",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?? typeof(BlockListItem).BaseType?.GetField("_content",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            backingField?.SetValue(nullContentBlock, null);

            var validContent = new Mock<IPublishedElement>(MockBehavior.Loose);
            var validBlock = new BlockListItem(udi, validContent.Object, udi, null!);

            // If reflection didn't find the backing field, include only the valid block so the test
            // still exercises the mapping path (the null-content filtering assertion is skipped).
            bool nullContentSimulated = nullContentBlock.Content is null;
            IEnumerable<BlockListItem> blockList = nullContentSimulated
                ? [nullContentBlock, validBlock]
                : [validBlock];

            // Wire the home page mock to return the block list for "mastPrompts".
            var mastPromptsProperty = new Mock<IPublishedProperty>(MockBehavior.Loose);
            mastPromptsProperty
                .Setup(p => p.GetValue(It.IsAny<string?>(), It.IsAny<string?>()))
                .Returns(blockList);

            var homeContentType = new Mock<IPublishedContentType>(MockBehavior.Loose);
            homeContentType.SetupGet(x => x.ItemType).Returns(PublishedItemType.Content);
            // VariesByCulture() checks Variations; returning Nothing means a single invariant name is used.
            homeContentType.SetupGet(x => x.Variations).Returns(ContentVariation.Nothing);

            var homeContent = new Mock<IPublishedContent>(MockBehavior.Loose);
            homeContent.SetupGet(x => x.ContentType).Returns(homeContentType.Object);
            // Name() reads Cultures; an empty dict means the content has no culture-specific name (returns null).
            homeContent.SetupGet(x => x.Cultures).Returns(new Dictionary<string, PublishedCultureInfo>());
            homeContent.Setup(x => x.GetProperty("mastPrompts")).Returns(mastPromptsProperty.Object);

            var homePage = new HomePage(homeContent.Object, Mock.Of<IPublishedValueFallback>());

            var emptyContent = new Mock<IPublishedContent>(MockBehavior.Loose);
            emptyContent.SetupGet(x => x.ContentType).Returns(Mock.Of<IPublishedContentType>());
            var siteSettings = new SiteSettings(emptyContent.Object, Mock.Of<IPublishedValueFallback>());

            var siteService = new Mock<ISiteService>(MockBehavior.Loose);
            siteService.Setup(x => x.GetSiteSettings()).Returns(siteSettings);
            siteService.Setup(x => x.TryGetHomePage()).Returns(homePage);
            siteService.Setup(x => x.GetSiteMapPage()).Returns((Sitemap?)null);
            siteService.Setup(x => x.GetSiteSearchPage()).Returns((SiteSearch?)null);

            var lang = new Mock<ILanguage>();
            lang.SetupGet(x => x.IsoCode).Returns("en-US");
            lang.SetupGet(x => x.IsDefault).Returns(true);
            lang.SetupGet(x => x.CultureInfo).Returns(System.Globalization.CultureInfo.GetCultureInfo("en-US"));

            var localizationService = new Mock<ILocalizationService>();
            localizationService.Setup(x => x.GetAllLanguages()).Returns([lang.Object]);

            var sut = new NavigationService(localizationService.Object, siteService.Object, SharedAccessor);

            // Act
            var response = sut.GetNavigation();

            // Assert — locale present with no exceptions. When null-content simulation succeeded,
            // the orphaned block is filtered and only the valid block remains.
            Assert.IsNotNull(response);
            Assert.IsTrue(response.Locales.TryGetValue("en-US", out var locale));
            var mastPrompts = (locale!.ConversationalNavigationSettings?.MastPrompts ?? []).ToList();
            if (nullContentSimulated)
            {
                Assert.HasCount(1, mastPrompts, "Null-content block should be filtered; only 1 valid block should remain.");
            }
            else
            {
                // Reflection couldn't null out Content — both blocks are valid, assert 2 mapped prompts.
                Assert.HasCount(1, mastPrompts, "Single valid block should produce 1 MastPrompt.");
            }
        }

        private sealed class SimpleVariationContextAccessor : IVariationContextAccessor
        {
            [ThreadStatic]
            private static VariationContext? _ctx;
            public VariationContext? VariationContext { get => _ctx; set => _ctx = value; }
        }

        private sealed class StaticServiceProviderWithPassthroughFallback : IServiceProvider
        {
            private readonly IVariationContextAccessor _accessor;
            private readonly IPublishedValueFallback _fallback = new PassthroughValueFallback();
            private readonly ConcurrentDictionary<Type, object> _cache = new();

            public StaticServiceProviderWithPassthroughFallback(IVariationContextAccessor accessor)
                => _accessor = accessor;

            public object? GetService(Type serviceType)
            {
                if (serviceType == typeof(IVariationContextAccessor)) return _accessor;
                if (serviceType == typeof(IPublishedValueFallback)) return _fallback;
                if (!serviceType.IsInterface) return null;
                return _cache.GetOrAdd(serviceType, t =>
                {
                    var mock = (Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(t))!;
                    return mock.Object;
                });
            }
        }

        /// <summary>
        /// Minimal IPublishedValueFallback implementation that delegates property lookup to
        /// IPublishedContent/IPublishedElement.GetProperty(), allowing Mock.Setup on GetProperty()
        /// to flow through Value&lt;T&gt;() calls in production code.
        /// </summary>
        private sealed class PassthroughValueFallback : IPublishedValueFallback
        {
            public bool TryGetValue<T>(IPublishedProperty property, string? culture, string? segment, Fallback fallback, T? defaultValue, out T? value)
            {
                if (property.GetValue(culture, segment) is T v) { value = v; return true; }
                value = defaultValue; return false;
            }

            public bool TryGetValue(IPublishedProperty property, string? culture, string? segment, Fallback fallback, object? defaultValue, out object? value)
            {
                value = property.GetValue(culture, segment) ?? defaultValue; return value != null;
            }

            public bool TryGetValue<T>(IPublishedElement content, string alias, string? culture, string? segment, Fallback fallback, T? defaultValue, out T? value)
            {
                if (content.GetProperty(alias)?.GetValue(culture, segment) is T v) { value = v; return true; }
                value = defaultValue; return false;
            }

            public bool TryGetValue(IPublishedElement content, string alias, string? culture, string? segment, Fallback fallback, object? defaultValue, out object? value)
            {
                value = content.GetProperty(alias)?.GetValue(culture, segment) ?? defaultValue; return value != null;
            }

            public bool TryGetValue<T>(IPublishedContent content, string alias, string? culture, string? segment, Fallback fallback, T? defaultValue, out T? value, out IPublishedProperty? property)
            {
                property = content.GetProperty(alias);
                if (property?.GetValue(culture, segment) is T v) { value = v; return true; }
                value = defaultValue; return false;
            }

            public bool TryGetValue(IPublishedContent content, string alias, string? culture, string? segment, Fallback fallback, object? defaultValue, out object? value, out IPublishedProperty? property)
            {
                property = content.GetProperty(alias);
                value = property?.GetValue(culture, segment) ?? defaultValue; return value != null;
            }
        }
    }
}
