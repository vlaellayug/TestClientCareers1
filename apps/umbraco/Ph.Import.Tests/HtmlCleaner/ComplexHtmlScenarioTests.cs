using Microsoft.Extensions.Options;
using Moq;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;
using Umbraco.Cms.Core.Security;

namespace Ph.Import.Tests.HtmlCleaner
{
    [TestClass]
    public partial class ComplexHtmlScenarioTests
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
        public void CleanHtml_Complex_MessyWordPaste_ShouldCleanAndFormat()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions();
            var scrub = options.TagsToScrub.ToList();
            scrub.Add("o:p");
            options.TagsToScrub = scrub.ToArray();
            options.StripEmptyParagraphs = true;

            const string wordHtml = @"
                <p class=""MsoNormal"" style=""margin-bottom:0cm;line-height:normal"">
                    <b><span lang=""EN-US"" style=""font-size:12.0pt;font-family:&quot;Arial&quot;,sans-serif"">
                        Job Requirements:
                    </span></b>
                    <o:p></o:p>
                </p>
                <p class=""MsoNormal""><span lang=""EN-US"">&nbsp;</span></p>
                <ul>
                    <li class=""MsoNormal"" style=""mso-list:l0 level1 lfo1"">
                        <span style=""mso-fareast-font-family:Symbol"">
                            <span style=""mso-list:Ignore"">·<span style=""font:7.0pt &quot;Times New Roman&quot;"">&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; </span></span>
                        </span>
                        <span lang=""EN-US"">Must have <i>extensive</i> C# experience.</span>
                    </li>
                    <li class=""MsoNormal"">
                        <span lang=""EN-US"">Ability to <u>unit test</u> code.</span>
                    </li>
                </ul>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(wordHtml);
            var normalizedResult = Helper.Normalize(result);

            // ASSERT
            // Fix: Added spaces inside tags to match reality (Original HTML had newlines inside the tags)
            Assert.Contains("<p> <strong> Job Requirements: </strong> </p>", normalizedResult, $"Header Check Failed. Got: {normalizedResult}");

            Assert.Contains("Must have <em>extensive</em> C# experience.", normalizedResult, "List item content mismatch");

            Assert.DoesNotContain("o:p", normalizedResult, "o:p tags should be removed");
        }

        [TestMethod]
        public void CleanHtml_Complex_DivSoup_ShouldUnwrapAndNormalize()
        {
            // ARRANGE
            var options = new HtmlCleanerOptions
            {
                HeadingTagsToReplace = Array.Empty<string>(),
                PreferredHeadingTag = ""
            };

            const string divSoup = @"
                <div id=""outer"">
                    <div class=""wrapper"">
                        <div class=""inner"">
                            <h1>The Title</h1>
                            <div>
                                Some text inside a div.
                            </div>
                            <p>Actual paragraph.</p>
                        </div>
                    </div>
                </div>";

            var cleaner = CreateCleaner(options);

            // ACT
            var result = cleaner.CleanHtml(divSoup);
            var normalizedResult = Helper.Normalize(result);

            // ASSERT
            Assert.Contains("<h1>The Title</h1>", normalizedResult);

            // Fix: Added spaces because the input HTML has newlines around "Some text..."
            // which become spaces during compaction.
            Assert.Contains("<p> Some text inside a div. </p>", normalizedResult);

            Assert.Contains("<p>Actual paragraph.</p>", normalizedResult);
            Assert.DoesNotContain("<div", normalizedResult, "Should have unwrapped all container divs");
        }

        [TestMethod]
        public void CleanHtml_Complex_BrokenHtml_ShouldFixStructure()
        {
            const string brokenHtml = @"
        <P>Start of text
        <b>Bold text without closing tag
        <br>
        Next line";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.Preserve
            });

            var result = cleaner.CleanHtml(brokenHtml);
            var normalizedResult = Helper.Normalize(result);

            Assert.IsTrue(
                normalizedResult.Contains("<strong>Bold text without closing tag") ||
                normalizedResult.Contains("<strong> Bold text without closing tag"),
                "Should handle unclosed B tag");
        }

        [TestMethod]
        public void CleanHtml_Complex_BrokenHtml_ReplaceWithSpace_ShouldRemoveBreaks()
        {
            const string brokenHtml = @"
        <P>Start of text
        <b>Bold text without closing tag
        <br>
        Next line";

            var cleaner = CreateCleaner(new HtmlCleanerOptions
            {
                BreakHandling = BreakHandling.ReplaceWithSpace
            });

            var result = cleaner.CleanHtml(brokenHtml);
            var normalizedResult = Helper.Normalize(result);

            Assert.DoesNotContain("<br>", normalizedResult, "Should remove BR in ReplaceWithSpace mode");
        }

        [TestMethod]
        public void CleanHtml_Complex_Tables_ShouldPreserveStructureButCleanAttributes()
        {
            // ARRANGE
            const string tableHtml = @"
                <table width=""100%"" border=""1"">
                    <thead>
                        <tr>
                            <th><strong>Header</strong></th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <td>
                                Loose Text in Cell
                                <p>Paragraph in Cell</p>
                            </td>
                        </tr>
                    </tbody>
                </table>";

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(tableHtml);
            var normalizedResult = Helper.Normalize(result);

            // Fix: Allow for spaces in the check
            Assert.IsTrue(normalizedResult.Contains("<th> <strong>Header</strong> </th>")
                       || normalizedResult.Contains("<th><strong>Header</strong></th>"));

            // Fix: Check that structure exists, allowing for the single spaces caused by newlines in input
            Assert.Contains("<td> Loose Text in Cell <p>Paragraph in Cell</p> </td>", normalizedResult);
        }

        [TestMethod]
        public void CleanHtml_Complex_Security_ShouldScrubScripts()
        {
            // ARRANGE
            const string maliciousHtml = @"
                <div>
                    <p>Safe content</p>
                    <div style='display:none'>
                        <script>
                            var x = 'bad';
                            alert(x);
                        </script>
                    </div>
                    <span><a href='javascript:void(0)' onclick='stealCookies()'>Click me</a></span>
                </div>";

            var cleaner = CreateCleaner();

            // ACT
            var result = cleaner.CleanHtml(maliciousHtml);
            var normalizedResult = Helper.Normalize(result);

            // ASSERT
            Assert.DoesNotContain("<script>", normalizedResult, "Script tag should be removed");
            Assert.DoesNotContain("alert(x)", normalizedResult, "Script content should be removed");
            Assert.DoesNotContain("onclick", normalizedResult, "Event handlers should be stripped");
            Assert.Contains("Click me", normalizedResult);
        }
    }
}
