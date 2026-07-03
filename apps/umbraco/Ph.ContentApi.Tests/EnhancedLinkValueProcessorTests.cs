using System.Collections.Generic;
using FluentAssertions;
using Ph.BasePackage.Converters.EnhancedLinkPicker;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Processing;
using Ph.ContentApi.Processing.Processors;
using Umbraco.Cms.Core.Models;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public class EnhancedLinkValueProcessorTests
    {
        private static EnhancedLink ExternalEnhancedLink(string? buttonType) => new()
        {
            Fields = buttonType is null ? null : new Dictionary<string, object?> { ["buttonType"] = buttonType },
            Link = new Link
            {
                Name = "Apply",
                Target = "_blank",
                Type = LinkType.External,
                Url = "https://x.test/apply"
            }
        };

        [TestMethod]
        public void CanHandle_EnhancedLink_True()
        {
            var processor = new EnhancedLinkValueProcessor();

            processor.CanHandle(ExternalEnhancedLink("primary")).Should().BeTrue();
        }

        [TestMethod]
        public void CanHandle_PlainString_False()
        {
            var processor = new EnhancedLinkValueProcessor();

            processor.CanHandle("hello").Should().BeFalse();
        }

        [TestMethod]
        public async Task ProcessAsync_SingleEnhancedLink_MapsLinkAndButtonType()
        {
            var processor = new EnhancedLinkValueProcessor();

            var result = await processor.ProcessAsync(ExternalEnhancedLink("primary"), context: null!);

            var item = result.Should().BeOfType<LinkItem>().Subject;
            item.Title.Should().Be("Apply");
            item.Target.Should().Be("_blank");
            item.LinkType.Should().Be("External");
            item.ButtonType.Should().Be("primary");
        }

        [TestMethod]
        public async Task ProcessAsync_NoFields_ButtonTypeIsNull()
        {
            var processor = new EnhancedLinkValueProcessor();

            var result = await processor.ProcessAsync(ExternalEnhancedLink(null), context: null!);

            var item = result.Should().BeOfType<LinkItem>().Subject;
            item.ButtonType.Should().BeNull();
        }

        [TestMethod]
        public async Task ProcessAsync_Collection_MapsEachItem()
        {
            var processor = new EnhancedLinkValueProcessor();
            var input = new List<EnhancedLink> { ExternalEnhancedLink("primary"), ExternalEnhancedLink("secondary") };

            var result = await processor.ProcessAsync(input, context: null!);

            var list = result.Should().BeAssignableTo<List<object>>().Subject;
            list.Should().HaveCount(2);
            list.Cast<LinkItem>().Select(l => l.ButtonType).Should().ContainInOrder("primary", "secondary");
        }
    }
}
