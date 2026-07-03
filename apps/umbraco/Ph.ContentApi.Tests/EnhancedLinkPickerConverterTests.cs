using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public class EnhancedLinkPickerConverterTests
    {
        private static IPublishedPropertyType PropertyTypeWithAlias(string alias)
        {
            var mock = new Mock<IPublishedPropertyType>();
            mock.SetupGet(p => p.EditorAlias).Returns(alias);
            return mock.Object;
        }

        [TestMethod]
        public void IsConverter_TrueForEnhancedLinkPickerAlias()
        {
            var converter = new EnhancedLinkPickerConverter(Mock.Of<IEnhancedLinkResolver>());

            converter.IsConverter(PropertyTypeWithAlias("Ph.EnhancedLinkPicker")).Should().BeTrue();
        }

        [TestMethod]
        public void IsConverter_FalseForOtherAlias()
        {
            var converter = new EnhancedLinkPickerConverter(Mock.Of<IEnhancedLinkResolver>());

            converter.IsConverter(PropertyTypeWithAlias("Umbraco.MultiUrlPicker")).Should().BeFalse();
        }

        [TestMethod]
        public void GetPropertyValueType_IsEnumerableEnhancedLink()
        {
            var converter = new EnhancedLinkPickerConverter(Mock.Of<IEnhancedLinkResolver>());

            converter.GetPropertyValueType(PropertyTypeWithAlias("Ph.EnhancedLinkPicker"))
                .Should().Be(typeof(IEnumerable<EnhancedLink>));
        }

        [TestMethod]
        public void ConvertSourceToIntermediate_ReturnsRawSource_WithoutResolving()
        {
            // The intermediate value is cached at Element level by Umbraco regardless of the
            // converter's cache level, so resolution must NOT happen here — only the raw JSON is kept.
            var resolver = new Mock<IEnhancedLinkResolver>();
            var converter = new EnhancedLinkPickerConverter(resolver.Object);

            var result = converter.ConvertSourceToIntermediate(
                Mock.Of<IPublishedElement>(),
                PropertyTypeWithAlias("Ph.EnhancedLinkPicker"),
                "[json]",
                false);

            result.Should().Be("[json]");
            resolver.Verify(r => r.Resolve(It.IsAny<string?>(), It.IsAny<bool>()), Times.Never);
        }

        private static IPublishedPropertyType PropertyTypeWithConfig(object? configuration)
        {
            var dataType = new PublishedDataType(1, EnhancedLinkPickerConverter.EditorAlias, new Lazy<object?>(() => configuration));
            var mock = new Mock<IPublishedPropertyType>();
            mock.SetupGet(p => p.EditorAlias).Returns(EnhancedLinkPickerConverter.EditorAlias);
            mock.SetupGet(p => p.DataType).Returns(dataType);
            return mock.Object;
        }

        [TestMethod]
        public void GetPropertyValueType_Single_WhenMaxNumberIsOne()
        {
            var converter = new EnhancedLinkPickerConverter(Mock.Of<IEnhancedLinkResolver>());
            var propertyType = PropertyTypeWithConfig(new EnhancedLinkPickerConfiguration { MaxNumber = 1 });

            converter.GetPropertyValueType(propertyType).Should().Be(typeof(EnhancedLink));
        }

        [TestMethod]
        public void GetPropertyValueType_Collection_WhenMaxNumberNotOne()
        {
            var converter = new EnhancedLinkPickerConverter(Mock.Of<IEnhancedLinkResolver>());
            var propertyType = PropertyTypeWithConfig(new EnhancedLinkPickerConfiguration { MaxNumber = 20 });

            converter.GetPropertyValueType(propertyType).Should().Be(typeof(IEnumerable<EnhancedLink>));
        }

        [TestMethod]
        public void ConvertIntermediateToObject_ResolvesRawSource_AndPassesPreview()
        {
            // Resolution now happens here (not in ConvertSourceToIntermediate) so it honours the
            // converter's PropertyCacheLevel and re-resolves the target node's live name/url.
            var resolved = new List<EnhancedLink> { new() { Fields = new Dictionary<string, object?> { ["buttonType"] = "primary" } } };
            var resolver = new Mock<IEnhancedLinkResolver>();
            resolver.Setup(r => r.Resolve("[json]", true)).Returns(resolved);
            var converter = new EnhancedLinkPickerConverter(resolver.Object);
            var propertyType = PropertyTypeWithConfig(new EnhancedLinkPickerConfiguration { MaxNumber = 20 });

            var result = converter.ConvertIntermediateToObject(
                Mock.Of<IPublishedElement>(), propertyType, PropertyCacheLevel.None, "[json]", true);

            result.Should().BeSameAs(resolved);
            resolver.Verify(r => r.Resolve("[json]", true), Times.Once);
        }

        [TestMethod]
        public void ConvertIntermediateToObject_Single_ReturnsFirstEnhancedLink()
        {
            var first = new EnhancedLink { Fields = new Dictionary<string, object?> { ["buttonType"] = "primary" } };
            var resolved = new List<EnhancedLink> { first, new() { Fields = new Dictionary<string, object?> { ["buttonType"] = "secondary" } } };
            var resolver = new Mock<IEnhancedLinkResolver>();
            resolver.Setup(r => r.Resolve("[json]", false)).Returns(resolved);
            var converter = new EnhancedLinkPickerConverter(resolver.Object);
            var propertyType = PropertyTypeWithConfig(new EnhancedLinkPickerConfiguration { MaxNumber = 1 });

            var result = converter.ConvertIntermediateToObject(
                Mock.Of<IPublishedElement>(), propertyType, PropertyCacheLevel.None, "[json]", false);

            result.Should().BeSameAs(first);
        }

        [TestMethod]
        public void ConvertIntermediateToObject_Single_ReturnsNullWhenEmpty()
        {
            var resolver = new Mock<IEnhancedLinkResolver>();
            resolver.Setup(r => r.Resolve(It.IsAny<string?>(), It.IsAny<bool>())).Returns(new List<EnhancedLink>());
            var converter = new EnhancedLinkPickerConverter(resolver.Object);
            var propertyType = PropertyTypeWithConfig(new EnhancedLinkPickerConfiguration { MaxNumber = 1 });

            var result = converter.ConvertIntermediateToObject(
                Mock.Of<IPublishedElement>(), propertyType, PropertyCacheLevel.None, "[]", false);

            result.Should().BeNull();
        }

        [TestMethod]
        public void ConvertIntermediateToObject_Collection_ReturnsAllWhenNotSingle()
        {
            var resolved = new List<EnhancedLink> { new() { Fields = new Dictionary<string, object?> { ["buttonType"] = "primary" } }, new() { Fields = new Dictionary<string, object?> { ["buttonType"] = "secondary" } } };
            var resolver = new Mock<IEnhancedLinkResolver>();
            resolver.Setup(r => r.Resolve("[json]", false)).Returns(resolved);
            var converter = new EnhancedLinkPickerConverter(resolver.Object);
            var propertyType = PropertyTypeWithConfig(new EnhancedLinkPickerConfiguration { MaxNumber = 20 });

            var result = converter.ConvertIntermediateToObject(
                Mock.Of<IPublishedElement>(), propertyType, PropertyCacheLevel.None, "[json]", false);

            result.Should().BeSameAs(resolved);
        }
    }
}
