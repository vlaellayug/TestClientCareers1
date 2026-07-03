using System.Text.Json.Serialization;
using FluentAssertions;
using Ph.ContentApi.Caching;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public sealed class PropertyInfoCacheTests
    {
        [TestInitialize]
        public void Setup() => PropertyInfoCache.ClearCache();

        [TestMethod]
        public void GetContentProperties_IncludesPublicReadableInstanceProperties()
        {
            var props = PropertyInfoCache.GetContentProperties(typeof(TestContentFixture))
                .Select(p => p.Name)
                .ToArray();

            props.Should().Contain(new[] { "Title", "ReadOnlyValue", "Settings" });
        }

        [TestMethod]
        public void GetContentProperties_ExcludesStaticWriteOnlyJsonIgnoreAndExcludedNames()
        {
            var props = PropertyInfoCache.GetContentProperties(typeof(TestContentFixture))
                .Select(p => p.Name)
                .ToArray();

            props.Should().NotContain("StaticValue");
            props.Should().NotContain("WriteOnlyValue");
            props.Should().NotContain("Ignored");
            props.Should().NotContain("Name");
        }

        [TestMethod]
        public void GetElementProperties_AppliesElementExclusionList()
        {
            var props = PropertyInfoCache.GetElementProperties(typeof(TestContentFixture))
                .Select(p => p.Name)
                .ToArray();

            props.Should().NotContain("Settings");
            props.Should().Contain("Title");
        }

        [TestMethod]
        public void GetContentProperties_CachesResultByType()
        {
            var first = PropertyInfoCache.GetContentProperties(typeof(TestContentFixture));
            var second = PropertyInfoCache.GetContentProperties(typeof(TestContentFixture));

            second.Should().BeSameAs(first);
        }

        [TestMethod]
        public void ClearCache_CausesFreshArrayOnNextCall()
        {
            var first = PropertyInfoCache.GetContentProperties(typeof(TestContentFixture));

            PropertyInfoCache.ClearCache();

            var second = PropertyInfoCache.GetContentProperties(typeof(TestContentFixture));
            second.Should().NotBeSameAs(first);
            second.Select(p => p.Name).Should().BeEquivalentTo(first.Select(p => p.Name));
        }

        [TestMethod]
        public void ContentAndElementCachesAreIndependent()
        {
            var content = PropertyInfoCache.GetContentProperties(typeof(TestContentFixture));
            var element = PropertyInfoCache.GetElementProperties(typeof(TestContentFixture));

            content.Should().NotBeSameAs(element);
            content.Select(p => p.Name).Should().Contain("Settings");
            element.Select(p => p.Name).Should().NotContain("Settings");
        }

        private sealed class TestContentFixture
        {
            public string Title { get; set; } = string.Empty;

            public int ReadOnlyValue => 42;

            public string Settings { get; set; } = string.Empty;

            public static string StaticValue { get; set; } = string.Empty;

            private string writeOnlyBacking = string.Empty;
            public string WriteOnlyValue
            {
                set => this.writeOnlyBacking = value;
            }

            [JsonIgnore]
            public string Ignored { get; set; } = string.Empty;

            public string Name { get; set; } = string.Empty;
        }
    }
}
