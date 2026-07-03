using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Extensions;
using Umbraco.Cms.Core.Strings;

namespace Ph.Tests.BasePackage.Extensions
{
    [TestClass]
    public class StringExtensionTests
    {
        [TestMethod()]
        public void ToIntCsvListTest()
        {
            var oneToSixRange = Enumerable.Range(1, 6).ToList();

            var ints = "1,2,3,4,5,6".ToCsvList().ToList();
            CollectionAssert.AreEqual(oneToSixRange, ints);

            ints = "1, 2, 3, 4 ,5 ,6 ".ToCsvList().ToList();
            CollectionAssert.AreEqual(oneToSixRange, ints);

            ints = "1|2|3|4|5|6 ".ToCsvList('|').ToList();
            CollectionAssert.AreEqual(oneToSixRange, ints);

            ints = "1,2,3,X,4,5,6,Y,Z".ToCsvList().ToList();
            CollectionAssert.AreEqual(oneToSixRange, ints);
        }

        [TestMethod]
        public void ReplaceNewlinesWith_NullString_ReturnsEmptyHtmlString()
        {
            // Arrange
            string? input = null;
            string replacement = "<br />";

            // Act
            IHtmlContent result = input!.ReplaceNewlinesWith(replacement);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(string.Empty, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_EmptyString_ReturnsEmptyHtmlString()
        {
            // Arrange
            string input = string.Empty;
            string replacement = "<br />";

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement!);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(string.Empty, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_StringWithOnlyLF_ReplacesCorrectly()
        {
            // Arrange
            string input = "Line1\nLine2\nLine3";
            string replacement = "<br />";

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement!);

            // Assert
            string expected = "Line1<br />Line2<br />Line3";
            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_StringWithOnlyCR_ReplacesCorrectly()
        {
            // Arrange
            string input = "Line1\rLine2\rLine3";
            string replacement = "<br />";

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement!);

            // Assert
            string expected = "Line1<br />Line2<br />Line3";
            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_StringWithCRLF_ReplacesCorrectly()
        {
            // Arrange
            string input = "Line1\r\nLine2\r\nLine3";
            string replacement = "<br />";

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement);

            // Assert
            string expected = "Line1<br />Line2<br />Line3";
            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_StringWithMixedLineEndings_ReplacesCorrectly()
        {
            // Arrange
            string input = "Line1\r\nLine2\nLine3\rLine4";
            string replacement = "<br />";

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement);

            // Assert
            string expected = "Line1<br />Line2<br />Line3<br />Line4";
            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_NullReplacement_ReplacesWithEmptyString()
        {
            // Arrange
            string input = "Line1\nLine2\r\nLine3\rLine4";
            string? replacement = null;

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement!);

            // Assert
            string expected = "Line1Line2Line3Line4";
            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_EmptyReplacement_RemovesNewlines()
        {
            // Arrange
            string input = "Line1\nLine2\r\nLine3\rLine4";
            string replacement = string.Empty;

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement);

            // Assert
            string expected = "Line1Line2Line3Line4";
            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_SpecialReplacement_ReplacesNewlinesCorrectly()
        {
            // Arrange
            string input = "Line1\nLine2\r\nLine3\rLine4";
            string replacement = "<br />";

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement);

            // Assert
            string expected = "Line1<br />Line2<br />Line3<br />Line4";
            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_NoNewlines_ReturnsOriginalString()
        {
            // Arrange
            string input = "This is a single line without any newlines.";
            string replacement = "<br />";

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement);

            // Assert
            Assert.AreEqual(input, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_ReplacementContainsNewline_DoesNotAffectOtherNewlines()
        {
            // Arrange
            string input = "Line1\nLine2\r\nLine3\rLine4";
            string replacement = "\n<br />\n";

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement);

            // Assert
            string expected = $"Line1{replacement}Line2{replacement}Line3{replacement}Line4";
            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWith_LongString_PerformanceTest()
        {
            // Arrange
            var lines = Enumerable.Range(1, 1000).Select(i => $"Line{i}");
            string input = string.Join(Environment.NewLine, lines);
            string replacement = "<br />";

            // Act
            IHtmlContent result = input.ReplaceNewlinesWith(replacement);

            // Assert
            string expected = string.Join(replacement, lines);
            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod]
        public void ReplaceNewlinesWithBreaks()
        {
            // Arrange
            string input = "Line1\nLine2\r\nLine3\rLine4";

            // Act
            IHtmlContent result = input.ReplaceNewlinesWithBreaks();

            // Assert
            string expected = $"Line1<br>Line2<br>Line3<br>Line4";
            Assert.AreEqual(expected, result.ToString());
        }

        [TestMethod]
        [DataRow(" This  is a   method to\n\n  compact white-space. ", "This is a method to compact white-space.")]
        [DataRow(" A  string    \n\r with a     carrot  is no carrot", "A string with a carrot is no carrot")]
        public void CompactWhiteSpaceTests(string input, string expected)
        {
            Assert.AreEqual(expected, input.CompactWhitespace());
        }

        [TestMethod]
        [DataRow("<p>Hello, <b>how</b> are you <em>today</em>?</p>", "<p>Hello, how are you today?</p>")]
        public void StripUnwantedTags(string input, string expected)
        {
            Assert.AreEqual(expected, input.StripUnwantedTags("b", "em"));
        }

        [TestMethod]
        public void StripAllTagsFromIHtmEncodedString()
        {
            var html = new HtmlEncodedString("<p>Hello, <b>how</b> are you <em>today</em>?</p>");

            Assert.AreEqual("Hello, how are you today?", html.StripTags());

            Assert.AreEqual(new HtmlEncodedString("Hello, how are you today?").ToString(), html.StripTags());
        }
    }
}
