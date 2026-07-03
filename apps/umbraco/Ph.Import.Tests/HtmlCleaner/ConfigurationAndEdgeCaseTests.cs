using Microsoft.Extensions.Options;
using Moq;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Umbraco.Cms.Core.Security;

namespace Ph.Import.Tests.HtmlCleaner
{
    [TestClass]
    public class ConfigurationAndEdgeCaseTests
    {
        private Mock<IHtmlSanitizer> _sanitizerMock = null!;
        private Mock<IOptions<HtmlCleanerOptions>> _optionsMock = null!;

        [TestInitialize]
        public void Setup()
        {
            _sanitizerMock = new Mock<IHtmlSanitizer>();
            _optionsMock = new Mock<IOptions<HtmlCleanerOptions>>();

            _sanitizerMock.Setup(x => x.Sanitize(It.IsAny<string>()))
                          .Returns<string>(s => s);
        }

        private DefaultHtmlCleaner CreateCleaner(HtmlCleanerOptions? options = null)
        {
            options ??= new HtmlCleanerOptions();
            _optionsMock.Setup(x => x.Value).Returns(options);
            return new DefaultHtmlCleaner(_sanitizerMock.Object, _optionsMock.Object);
        }

        [TestMethod]
        public void CleanHtml_Config_AttributeWhitelist_ShouldRemoveUnwantedAttributes()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                // We explicitly say: Keep 'data-*' and 'href'. Everything else (like 'onclick', 'style') goes.
                AttributesToKeep = ["href", "data-*"]
            };

            const string input = "<a href='#' onclick='alert(1)' style='color:red' data-id='123'>Link</a>";
            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.Contains("href", result, "Should keep href");
            Assert.Contains("data-id", result, "Should keep data attributes");
            Assert.DoesNotContain("onclick", result, "Should strip onclick");
            Assert.DoesNotContain("style", result, "Should strip style");
        }

        [TestMethod]
        public void CleanHtml_Config_StripEmptyParagraphs_ShouldRemoveWhitespaceOnlyPs()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                StripEmptyParagraphs = true
            };

            // Input has:
            // 1. Valid P
            // 2. P with &nbsp; (should be stripped)
            // 3. P with whitespace (should be stripped)
            // 4. Empty P (should be stripped)
            const string input = "<p>Content</p><p>&nbsp;</p><p>   </p><p></p>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            // We expect only the first paragraph to remain
            Assert.AreEqual("<p>Content</p>", result.Trim());
        }

        [TestMethod]
        public void CleanHtml_Config_CompactWhitespace_ShouldCollapseDoubleSpaces()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                CompactWhitespace = true
            };

            // Note: We use a string that won't be altered by HTML parsing alone.
            // "Hello     World" inside a P tag.
            const string input = "<p>Hello     World</p>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            // The CleanHtml method calls .CompactWhitespace() at the very end.
            Assert.AreEqual("<p>Hello World</p>", result);
        }

        [TestMethod]
        public void CleanHtml_EdgeCase_Entities_ShouldBePreservedAndNotDoubleEncoded()
        {
            // ARRANGE
            // "Tom & Jerry" -> & should be &amp; in HTML.
            // "5 > 4" -> > should be &gt;
            // "Copyright &copy;" -> &copy; should be preserved or rendered as symbol
            const string input = "<p>Tom & Jerry</p><p>5 > 4</p><p>&copy; 2024</p>";

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            // HtmlAgilityPack handles encoding automatically. We just want to ensure we didn't break it.
            // Usually, HAP outputs &amp; for &
            Assert.IsTrue(result.Contains("Tom &amp; Jerry") || result.Contains("Tom & Jerry"),
                "Basic ampersands should be handled safely");

            // Should not see double encoding like &amp;amp;
            Assert.DoesNotContain("&amp;amp;", result, "Should not double encode entities");
        }

        [TestMethod]
        public void CleanHtml_Config_HeadingReplacement_ShouldOnlyTargetConfiguredTags()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                // Only replace H1, leave H2 alone
                HeadingTagsToReplace = ["h1"],
                PreferredHeadingTag = "h3"
            };

            const string input = "<h1>Main Title</h1><h2>Sub Title</h2>";
            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.Contains("<h3>Main Title</h3>", result, "H1 should become H3");
            Assert.Contains("<h2>Sub Title</h2>", result, "H2 should remain H2");
        }

        [TestMethod]
        public void CleanHtml_EdgeCase_NullOrEmptyInput_ShouldReturnEmptyString()
        {
            // ARRANGE
            var cleaner = CreateCleaner();

            // ACT & ASSERT
            Assert.AreEqual(string.Empty, cleaner.CleanHtml(null));
            Assert.AreEqual(string.Empty, cleaner.CleanHtml(""));
        }

        [TestMethod]
        public void CleanHtml_Divs_DeeplyNestedBlocks_ShouldUnwrap_NotConvertToParagraph()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                ReplaceDivsWithParagraphs = true,
                // CRITICAL: We must remove 'span' from the unwrap list to test this specific nesting scenario
                TagsToUnwrap = ["u", "font", "center"]
            };

            var input = "<div><span><p>Deep Content</p></span></div>";

            // Now the span should survive, and the outer div should be unwrapped 
            // because it detects the <p> deep inside.
            var expected = "<span><p>Deep Content</p></span>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.AreEqual(expected, result);
        }
    }
}
