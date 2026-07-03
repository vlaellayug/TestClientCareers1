using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Umbraco.Cms.Core.Security;

namespace Ph.Import.Tests.HtmlCleaner
{
    [TestClass]
    public class RobustnessTests
    {
        private Mock<IHtmlSanitizer> _sanitizerMock = null!;
        private Mock<IOptions<HtmlCleanerOptions>> _optionsMock = null!;

        [TestInitialize]
        public void Setup()
        {
            _sanitizerMock = new Mock<IHtmlSanitizer>();
            _optionsMock = new Mock<IOptions<HtmlCleanerOptions>>();

            // Default passthrough
            _sanitizerMock.Setup(x => x.Sanitize(It.IsAny<string>()))
                          .Returns<string>(s => s);
        }

        private DefaultHtmlCleaner CreateCleaner(HtmlCleanerOptions? options = null)
        {
            options ??= new HtmlCleanerOptions();
            _optionsMock.Setup(x => x.Value).Returns(options);
            return new DefaultHtmlCleaner(_sanitizerMock.Object, _optionsMock.Object);
        }

        /// <summary>
        /// Scenario: Illegal HTML where a Block element is inside an Inline element.
        /// Browsers often render this, but parsers get confused.
        /// Input: <span><div>Block</div></span>
        /// Expectation: The cleaner should unwrap the span (default behavior) or break the span.
        /// </summary>
        [TestMethod]
        public void CleanHtml_Robustness_BlockInsideInline_ShouldNormalize()
        {
            // ARRANGE
            // <span> is in TagsToUnwrap by default.
            const string input = "<span><div>Content</div></span>";
            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);
            var normalized = Helper.Normalize(result);

            // ASSERT
            // The span should disappear, leaving the div (which might then be processed into a P or unwrapped)
            // If the inner div is unwrapped (contains no block), it becomes <p>.
            // Result: <p>Content</p>
            Assert.AreEqual("<p>Content</p>", normalized);
        }

        /// <summary>
        /// Scenario: Orphaned closing tags which crash some regex-based parsers.
        /// </summary>
        [TestMethod]
        public void CleanHtml_Robustness_OrphanedClosingTags_ShouldNotCrash()
        {
            // ARRANGE
            const string input = "Content without opener</p></div>";
            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);
            var normalized = Helper.Normalize(result);

            // ASSERT
            // HAP usually drops orphaned closing tags or implicitly opens them.
            // We just want to ensure it doesn't throw and preserves content.
            Assert.Contains("Content without opener", normalized);
        }

        /// <summary>
        /// Scenario: Nested Lists that are malformed (LI directly inside UL, but sometimes UL inside UL without LI).
        /// </summary>
        [TestMethod]
        public void CleanHtml_Robustness_DeeplyNestedMalformedLists_ShouldPreserveContent()
        {
            // ARRANGE
            // Valid: <ul><li><ul>...</ul></li></ul>
            // Malformed (common): <ul><ul><li>...</li></ul></ul>
            const string input = @"
                <ul>
                    <li>Item 1</li>
                    <ul>
                        <li>Nested Item</li>
                    </ul>
                </ul>";

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);
            var normalized = Helper.Normalize(result);

            // ASSERT
            // We want to ensure "Nested Item" didn't get scrubbed or fused.
            Assert.Contains("Nested Item", normalized);
            Assert.Contains("<li>Item 1</li>", normalized);
            // The structure might vary (HAP might move the nested UL inside the LI), 
            // but as long as it's valid HTML output, we are good.
        }

        /// <summary>
        /// Scenario: "Tag Soup" where tags are intermingled incorrectly.
        /// Input: <b>Bold <i>Mixed</b> Italic</i>
        /// </summary>
        [TestMethod]
        public void CleanHtml_Robustness_TagSoup_ShouldCloseTagsCorrectly()
        {
            // ARRANGE
            const string input = "<b>Bold <i>Mixed</b> Italic</i>";
            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);
            var normalized = Helper.Normalize(result);

            // ASSERT
            // 1. Verify structural fix: <b> -> <strong>, <i> -> <em>
            // HAP fixes the nesting: <b>Bold <i>Mixed</i></b>...
            Assert.Contains("<strong>Bold <em>Mixed</em></strong>", normalized, "The nested <i> should be closed automatically by the parser when it hits </b>");

            // 2. Verify content preservation
            Assert.Contains("Italic", normalized, "The text 'Italic' should be preserved");

            // NOTE: We do NOT assert that </i> is removed here. 
            // HtmlAgilityPack leaves orphaned tags as text. 
            // In production, the IHtmlSanitizer (which we mocked to do nothing) would remove the stray </i>.
            // Since this unit test isolates DefaultHtmlCleaner logic, we only care that the structure was normalized.
        }

        /// <summary>
        /// Scenario: Self-closing tags on non-void elements.
        /// e.g., <div /> is valid XML but invalid HTML5 (div is not void). 
        /// HAP treats <div/> as a start tag <div>, swallowing following content until end of doc or next </div>.
        /// </summary>
        [TestMethod]
        public void CleanHtml_Robustness_SelfClosingDiv_ShouldExpand()
        {
            // ARRANGE
            const string input = "<div class='wrapper' /> <p>Content</p>";
            // If HAP reads <div /> as open <div>, "Content" becomes a child of it.
            // Your cleaner unwraps divs. So "Content" should survive.

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);
            var normalized = Helper.Normalize(result);

            // ASSERT
            Assert.Contains("<p>Content</p>", normalized);
        }

        /// <summary>
        /// Scenario: Attributes with weird casing and spacing (Legacy/Hacker inputs).
        /// </summary>
        [TestMethod]
        public void CleanHtml_Robustness_WeirdAttributes_ShouldClean()
        {
            // ARRANGE
            // Mixed case attribute, spaces around equals, unquoted value
            const string input = "<a HREF =  http://example.com  TARGET=_blank>Link</a>";

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            // 1. URL Check: Just verify the URL is present. 
            //    (HAP might keep the spaces from the input depending on exact parsing rules, 
            //     so we don't strict match 'href="http')
            Assert.Contains("http://example.com", result, "The URL should be preserved");

            // 2. Attribute Name Normalization: HREF should become href (lowercase)
            Assert.Contains("href=", result, "Attribute names should be lowercased");

            // 3. Security Check: The cleaner MUST still identify the target="_blank" (even if malformed input)
            //    and add the rel="noopener noreferrer".
            Assert.IsTrue(result.Contains("rel=\"noopener noreferrer\"") || result.Contains("rel='noopener noreferrer'"),
                "Security attributes must be applied even to messy tags");
        }
    }
}
