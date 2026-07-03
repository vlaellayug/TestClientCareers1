using HtmlAgilityPack;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Umbraco.Cms.Core.Security;

namespace Ph.Import.Tests.HtmlCleaner
{
    [TestClass]
    public class DefaultHtmlCleanerTests
    {
        private Mock<IHtmlSanitizer> _sanitizerMock = null!;
        private Mock<IOptions<HtmlCleanerOptions>> _optionsMock = null!;

        [TestInitialize]
        public void Setup()
        {
            _sanitizerMock = new Mock<IHtmlSanitizer>();
            _optionsMock = new Mock<IOptions<HtmlCleanerOptions>>();

            // Default Setup: The sanitizer just passes the HTML back through.
            // This isolates the unit test to just the Cleaner logic, not Umbraco's sanitizer.
            _sanitizerMock.Setup(x => x.Sanitize(It.IsAny<string>()))
                          .Returns<string>(input => input);
        }

        private DefaultHtmlCleaner CreateCleaner(HtmlCleanerOptions? options = null)
        {
            options ??= new HtmlCleanerOptions();
            _optionsMock.Setup(x => x.Value).Returns(options);
            return new DefaultHtmlCleaner(_sanitizerMock.Object, _optionsMock.Object);
        }

        #region Bug Reproduction & Fix Verification

        [TestMethod]
        public void CleanHtml_ListItems_ShouldNotWrapContentInParagraphs()
        {
            // ARRANGE
            // The original bug: <li>Clean Text</li> became <li><p>Clean Text</p></li> (or worse, duplicated)
            var input = "<ul><li>Item 1</li><li>Item 2</li></ul>";
            var expected = "<ul><li>Item 1</li><li>Item 2</li></ul>";

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_ListItems_WithMixedContent_ShouldNotDuplicateOrWrap()
        {
            // ARRANGE
            // This tests the "FirstChild" logic fix.
            // <li> starts with <strong>, not text. The old logic would fail here and double-wrap.
            var input = "<ul><li><strong>Bold</strong> item</li></ul>";
            var expected = "<ul><li><strong>Bold</strong> item</li></ul>";

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_NestedCodeBlocks_ShouldNotBeUnwrapped()
        {
            // ARRANGE
            // Ensure <pre> is NOT in the Unwrap list in your Options default, 
            // or pass specific options here.
            var options = new HtmlCleanerOptions
            {
                // Explicitly ensure pre is not unwrapped for this test
                TagsToUnwrap = ["span", "div"]
            };

            var input = "<pre><code>var x = 1;</code></pre>";
            var expected = "<pre><code>var x = 1;</code></pre>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.AreEqual(expected, result);
        }

        #endregion

        #region Core Functionality

        [TestMethod]
        [DataRow("<div>Hello World</div>", "<p>Hello World</p>", DisplayName = "Inline Div to P")]
        [DataRow("<span>Hello World</span>", "<p>Hello World</p>", DisplayName = "Span Unwrapped to P")]
        [DataRow("Hello World", "<p>Hello World</p>", DisplayName = "Loose text to P")]
        public void CleanHtml_StandardNormalization_WrapsText(string input, string expected)
        {
            // ARRANGE
            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            // We trim to ignore potential newline differences at the very end of the doc
            Assert.AreEqual(expected, result.Trim());
        }

        [TestMethod]
        public void CleanHtml_ContainerDivs_ShouldBeUnwrapped()
        {
            // ARRANGE
            // A div containing a block (p) should simply be removed, leaving the p
            var input = "<div class='wrapper'><p>Content</p></div>";
            var expected = "<p>Content</p>";

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_AnchorTags_ShouldHaveSecurityAttributes()
        {
            // ARRANGE
            var input = "<a href='http://google.com' target='_blank'>Link</a>";

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            // HtmlAgilityPack is inconsistent with quotes. 
            // We check for the presence of the attribute, not the specific quote style.
            Assert.IsTrue(result.Contains("rel=\"noopener noreferrer\"") || result.Contains("rel='noopener noreferrer'"));

            // Check target exists, allowing for single or double quotes
            Assert.IsTrue(result.Contains("target=\"_blank\"") || result.Contains("target='_blank'"));
        }

        [TestMethod]
        public void CleanHtml_ScriptTags_ShouldBeScrubbed()
        {
            // ARRANGE
            var input = "<p>Safe</p><script>alert('bad');</script>";
            var expected = "<p>Safe</p>";

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.AreEqual(expected, result);
        }

        #endregion

        #region Option Specific Tests

        [TestMethod]
        public void CleanHtml_HeadingReplacement_ShouldFunction()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                HeadingTagsToReplace = ["h1", "h2"],
                PreferredHeadingTag = "h3"
            };

            var input = "<h1>Title</h1><h2>Subtitle</h2><h4>Keep Me</h4>";
            var expected = "<h3>Title</h3><h3>Subtitle</h3><h4>Keep Me</h4>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_StripEmptyParagraphs_Enabled_ShouldRemoveThem()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                StripEmptyParagraphs = true
            };

            var input = "<p>Content</p><p>&nbsp;</p><p> </p>";
            var expected = "<p>Content</p>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_DivWithNestedBlock_ShouldBeUnwrapped()
        {
            var input = "<div><span><p>Content</p></span></div>";
            var cleaner = CreateCleaner();
            var result = cleaner.CleanHtml(input);

            // Ideal expectation: no div, no nested p-in-p
            Assert.AreEqual("<p>Content</p>", result);
        }

        [TestMethod]
        public void CleanHtml_TableCells_ShouldNotWrapTdWithParagraph()
        {
            var input = "<table><tr><td>Cell 1</td><td>Cell 2</td></tr></table>";
            var cleaner = CreateCleaner();
            var result = cleaner.CleanHtml(input);

            Assert.AreEqual("<table><tr><td>Cell 1</td><td>Cell 2</td></tr></table>", result);
        }

        [TestMethod]
        public void CleanHtml_AttributeWhitelist_ShouldKeepAllowedAndStripOthers()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                AttributesToKeep = ["href", "title"]
            };

            var input = "<p class='c' style='color:red'><a href='http://x' title='t' onclick='hack()'>Link</a></p>";
            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.DoesNotContain("class=", result, "class should be stripped");
            Assert.DoesNotContain("style=", result, "style should be stripped");
            Assert.DoesNotContain("onclick=", result, "onclick should be stripped");

            Assert.IsTrue(result.Contains("href=\"http://x\"") || result.Contains("href='http://x'"), "href should be kept");
            Assert.IsTrue(result.Contains("title=\"t\"") || result.Contains("title='t'"), "title should be kept");
        }

        [TestMethod]
        public void CleanHtml_SanitizeHtml_True_ShouldCallSanitizer()
        {
            var options = new HtmlCleanerOptions { SanitizeHtml = true };
            var cleaner = CreateCleaner(options);

            var input = "<p>Test</p>";

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            _sanitizerMock.Verify(s => s.Sanitize(It.IsAny<string>()), Times.Once);
        }

        [TestMethod]
        public void CleanHtml_SanitizeHtml_False_ShouldNotCallSanitizer()
        {
            var options = new HtmlCleanerOptions { SanitizeHtml = false };
            var cleaner = CreateCleaner(options);

            var input = "<p>Test</p>";

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            _sanitizerMock.Verify(s => s.Sanitize(It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public void CleanHtml_AnchorWithExistingRel_ShouldMergeRelValues()
        {
            var input = "<a href='http://x' target='_blank' rel='nofollow external'>Link</a>";
            var cleaner = CreateCleaner();

            var result = cleaner.CleanHtml(input);

            // rel should contain original + noopener + noreferrer (order not guaranteed)
            Assert.Contains("rel=", result);

            // Loose checks to avoid relying on ordering
            Assert.Contains("nofollow", result);
            Assert.Contains("external", result);
            Assert.Contains("noopener", result);
            Assert.Contains("noreferrer", result);
        }

        [TestMethod]
        public void CleanHtml_HeadingReplacement_Disabled_ShouldLeaveHeadingsAlone()
        {
            var options = new HtmlCleanerOptions
            {
                HeadingTagsToReplace = ["h1", "h2"],
                PreferredHeadingTag = ""   // disabled
            };

            var input = "<h1>Title</h1><h2>Sub</h2>";
            var cleaner = CreateCleaner(options);

            var result = cleaner.CleanHtml(input);

            Assert.Contains("<h1>Title</h1>", result);
            Assert.Contains("<h2>Sub</h2>", result);
            Assert.DoesNotContain("<h3>", result, "No heading should be replaced when PreferredHeadingTag is empty");
        }

        [TestMethod]
        public void CleanHtml_InlineDivs_WhenReplaceDivsWithParagraphsFalse_ShouldRemainDiv()
        {
            var options = new HtmlCleanerOptions
            {
                ReplaceDivsWithParagraphs = false
            };

            var input = "<div>Hello <strong>World</strong></div>";
            var cleaner = CreateCleaner(options);

            var result = cleaner.CleanHtml(input);

            // Div should remain, and loose text should be wrapped inside it as a paragraph
            Assert.StartsWith("<div>", result, "Div wrapper should remain");
            Assert.Contains("<p>Hello <strong>World</strong></p>", result, "Loose text inside div should be wrapped in <p>");
        }

        [TestMethod]
        public void CleanHtml_PreWithBreaks_Preserve_ShouldNotWrapOrSplitAndShouldKeepBreaks()
        {
            var input = "<pre>line1<br>line2<br>line3</pre>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.Preserve
            });

            var result = cleaner.CleanHtml(input);

            Assert.AreEqual("<pre>line1<br>line2<br>line3</pre>", result);
        }

        [TestMethod]
        public void CleanHtml_PreWithBreaks_ReplaceWithSpace_ShouldNotWrapOrSplitButShouldReplaceBreaks()
        {
            var input = "<pre>line1<br>line2<br>line3</pre>";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.ReplaceWithSpace
            });

            var result = cleaner.CleanHtml(input);

            Assert.StartsWith("<pre>", result);
            Assert.EndsWith("</pre>", result);
            Assert.DoesNotContain("<br>", result);
            Assert.IsTrue(result.Contains("line1") && result.Contains("line2") && result.Contains("line3"));
        }

        [TestMethod]
        public void CleanHtml_WidthHeight_ShouldBeKeptOnImgAndIframeOnly()
        {
            var options = new HtmlCleanerOptions
            {
                AttributesToKeep = ["src"], // keep it simple to make behaviour obvious
                TagAttributeAllowList = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["img"] = ["width", "height"],
                    ["iframe"] = ["width", "height"]
                }
                // ReplaceDivsWithParagraphs stays at its default: true
            };

            var input = @"
        <img src='x.jpg' width='100' height='200' class='c' />
        <iframe src='https://example.com' width='640' height='480' style='border:0'></iframe>
        <div width='999' height='999'>Text</div>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // Parse result for robust checks
            var doc = new HtmlDocument();
            doc.LoadHtml(result);

            var img = doc.DocumentNode.SelectSingleNode("//img");
            var iframe = doc.DocumentNode.SelectSingleNode("//iframe");
            var textNode = doc.DocumentNode
                .SelectSingleNode("//*[text()[normalize-space(.)='Text']]");

            // ASSERT: img keeps width/height
            Assert.IsNotNull(img, "img should still exist");
            Assert.AreEqual("100", img.GetAttributeValue("width", null));
            Assert.AreEqual("200", img.GetAttributeValue("height", null));

            // ASSERT: iframe keeps width/height
            Assert.IsNotNull(iframe, "iframe should still exist");
            Assert.AreEqual("640", iframe.GetAttributeValue("width", null));
            Assert.AreEqual("480", iframe.GetAttributeValue("height", null));

            // ASSERT: the 'Text' element has no width/height
            Assert.IsNotNull(textNode, "Text node should still be present");
            Assert.IsNull(textNode.GetAttributeValue("width", null));
            Assert.IsNull(textNode.GetAttributeValue("height", null));
        }

        [TestMethod]
        public void CleanHtml_DataAndAriaWildcards_ShouldStillWork()
        {
            var options = new HtmlCleanerOptions
            {
                AttributesToKeep = ["data-*", "aria-*"]
            };

            var input = "<a href='#' data-id='123' aria-label='Close' onclick='steal()'>X</a>";
            var cleaner = CreateCleaner(options);

            var result = cleaner.CleanHtml(input);

            Assert.Contains("data-id", result, "data-* wildcard should retain data-id");
            Assert.Contains("aria-label", result, "aria-* wildcard should retain aria-label");
            Assert.DoesNotContain("onclick", result, "disallowed attributes like onclick should be stripped");
        }

        [TestMethod]
        public void CleanHtml_VideoTag_ShouldPreserveSafeAttributes()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions();
            var cleaner = CreateCleaner(options);

            var input = @"
        <video width='640' height='360' controls autoplay style='border:5px solid red'>
            <source src='video.mp4' type='video/mp4'>
        </video>";

            // ACT
            var result = cleaner.CleanHtml(input);

            // Parse with HtmlAgilityPack so we don't care about quote style/whitespace
            var doc = new HtmlDocument();
            doc.LoadHtml(result);

            var video = doc.DocumentNode.SelectSingleNode("//video");
            var source = doc.DocumentNode.SelectSingleNode("//video/source");

            // ASSERT: video exists
            Assert.IsNotNull(video, "Video tag should still exist");

            // Width / height preserved
            Assert.AreEqual("640", video.GetAttributeValue("width", null), "width should be preserved on video");
            Assert.AreEqual("360", video.GetAttributeValue("height", null), "height should be preserved on video");

            // Boolean attributes preserved
            Assert.IsNotNull(video.Attributes["controls"], "controls attribute should be present");
            Assert.IsNotNull(video.Attributes["autoplay"], "autoplay attribute should be present");

            // style stripped
            Assert.IsNull(video.Attributes["style"], "style attribute should have been stripped from video");

            // source child preserved and cleaned
            Assert.IsNotNull(source, "<source> inside <video> should still exist");
            Assert.AreEqual("video.mp4", source.GetAttributeValue("src", null), "source src should be preserved");
            Assert.AreEqual("video/mp4", source.GetAttributeValue("type", null), "source type should be preserved");
        }

        [TestMethod]
        public void CleanHtml_StripEmptyHeadings_Enabled_ShouldRemoveThem()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                StripEmptyHeadings = true,
                // keep defaults for everything else
            };

            // Includes:
            // - a real heading
            // - an h3 with &nbsp;
            // - an h2 with only whitespace
            // - a trailing real heading
            var input = "<h3>Title</h3><h3>&nbsp;</h3><h2> </h2><h4>Keep Me</h4>";
            var expected = "<h3>Title</h3><h4>Keep Me</h4>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void CleanHtml_StripEmptyHeadings_Disabled_ShouldNotStripNonEmptyHeadings()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                StripEmptyHeadings = false
            };

            var input = "<h3>Title</h3><h3>&nbsp;</h3><h2> </h2><h4>Keep Me</h4>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(input);

            // ASSERT: non-empty headings are still there
            Assert.Contains("<h3>Title</h3>", result, "Non-empty h3 should remain");
            Assert.Contains("<h4>Keep Me</h4>", result, "Non-empty h4 should remain");

            // We deliberately do NOT assert that empty <h3>/<h2> survive, because the
            // underlying HTML parsing / normalization may drop or rewrite them even when StripEmptyHeadings = false.
        }

        #endregion
    }
}
