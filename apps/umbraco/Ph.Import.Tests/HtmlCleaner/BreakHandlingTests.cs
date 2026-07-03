using Microsoft.Extensions.Options;
using Moq;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Umbraco.Cms.Core.Security;

namespace Ph.Import.Tests.HtmlCleaner
{
    [TestClass]
    public class BreakHandlingTests
    {
        private Mock<IHtmlSanitizer> _sanitizerMock = null!;
        private Mock<IOptions<HtmlCleanerOptions>> _optionsMock = null!;

        [TestInitialize]
        public void Setup()
        {
            _sanitizerMock = new Mock<IHtmlSanitizer>();
            _optionsMock = new Mock<IOptions<HtmlCleanerOptions>>();
            _sanitizerMock.Setup(x => x.Sanitize(It.IsAny<string>())).Returns<string>(s => s);
        }

        private DefaultHtmlCleaner CreateCleaner(HtmlCleanerOptions? options = null)
        {
            options ??= new HtmlCleanerOptions();
            _optionsMock.Setup(x => x.Value).Returns(options);
            return new DefaultHtmlCleaner(_sanitizerMock.Object, _optionsMock.Object);
        }

        [TestMethod]
        public void CleanHtml_DefaultOptions_ShouldPreserveBreakTags()
        {
            var input = "<p>Line 1<br>Line 2<br>Line 3</p>";
            var expected = "<p>Line 1<br>Line 2<br>Line 3</p>";

            var cleaner = CreateCleaner();

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_Preserve_ShouldKeepBreakTags()
        {
            var input = "<p>• Item 1<br>• Item 2<br>• Item 3</p>";
            var expected = "<p>• Item 1<br>• Item 2<br>• Item 3</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.Preserve
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_Preserve_ShouldKeepBreaksInsideStrong()
        {
            var input = "<p><strong>Title<br>Function<br>Contract</strong></p>";
            var expected = "<p><strong>Title<br>Function<br>Contract</strong></p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.Preserve
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_SplitParagraphs_MultipleBreaks_ShouldCreateMultipleParagraphs()
        {
            var input = "<p>• Item 1<br>• Item 2<br>• Item 3</p>";
            var expected = "<p>• Item 1</p><p>• Item 2</p><p>• Item 3</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.SplitParagraphs
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_SplitParagraphs_ConsecutiveBreaks_WithStripEmpty_ShouldCollapse()
        {
            var input = "<p>Top<br><br>Bottom</p>";
            var expected = "<p>Top</p><p>Bottom</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.SplitParagraphs,
                StripEmptyParagraphs = true
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_SplitParagraphs_AtStartOrEnd_ShouldHandleGracefully()
        {
            var input = "<p><br>Text<br></p>";
            var expected = "<p>Text</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.SplitParagraphs,
                StripEmptyParagraphs = true,
                StripTrailingBreaks = true
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_ReplaceWithSpace_InsideDiv_ShouldFlattenAndWrapText()
        {
            var options = new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.ReplaceWithSpace,
                ReplaceDivsWithParagraphs = false
            };

            var input = "<div>Line 1<br>Line 2</div>";
            var expected = "<div><p>Line 1 Line 2</p></div>";

            var cleaner = CreateCleaner(options);

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_SplitParagraphs_InsideSpan_ShouldSplit_BecauseSpanIsUnwrapped()
        {
            var input = "<p><span>Line 1<br>Line 2</span></p>";
            var expected = "<p>Line 1</p><p>Line 2</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.SplitParagraphs
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_SplitParagraphs_InsideStrong_ShouldFallbackToSpace()
        {
            var input = "<p><strong>Bold<br>Text</strong></p>";
            var expected = "<p><strong>Bold Text</strong></p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.SplitParagraphs
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_SplitParagraphs_MixedContent_ShouldSplitCorrectly()
        {
            var input = "<p>Start<br>Middle<br>End</p>";
            var expected = "<p>Start</p><p>Middle</p><p>End</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.SplitParagraphs
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_SplitParagraphs_RealWorldJobDescriptionSnippet_ShouldCreateDistinctParagraphs()
        {
            var input = "<p>Responsibilities<br>• Directing data...<br>• Exploring capabilities...</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.SplitParagraphs
            });

            var result = cleaner.CleanHtml(input);

            Assert.Contains("<p>Responsibilities</p>", result);
            Assert.Contains("<p>• Directing data...</p>", result);
            Assert.Contains("<p>• Exploring capabilities...</p>", result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_SplitParagraphs_ConsecutiveBreaks_ShouldIgnoreEmptySegments()
        {
            var input = "<p>Top<br><br>Bottom</p>";
            var expected = "<p>Top</p><p>Bottom</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.SplitParagraphs,
                StripEmptyParagraphs = false
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_SplitParagraphs_LeadingAndTrailing_ShouldBeIgnored()
        {
            var input = "<p><br>Text<br></p>";
            var expected = "<p>Text</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.SplitParagraphs
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_SplitParagraphs_WithIcons_ShouldPreserveEmptyElements()
        {
            var input = "<p><i class='icon'></i><br>Text</p>";
            var expected = "<p><em></em></p><p>Text</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.SplitParagraphs
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_BreakHandling_ReplaceWithSpace_ShouldFlattenBreaksToSpaces()
        {
            var input = "<p>Line 1<br>Line 2</p>";
            var expected = "<p>Line 1 Line 2</p>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.ReplaceWithSpace
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_Divs_DeeplyNestedBlocks_ShouldUnwrap_NotConvertToParagraph()
        {
            var options = new HtmlCleanerOptions
            {
                ReplaceDivsWithParagraphs = true,
                TagsToUnwrap = ["u", "font", "center"]
            };

            var input = "<div><span><p>Deep Content</p></span></div>";
            var expected = "<span><p>Deep Content</p></span>";

            var cleaner = CreateCleaner(options);

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual(expected, result);
        }
    }
}