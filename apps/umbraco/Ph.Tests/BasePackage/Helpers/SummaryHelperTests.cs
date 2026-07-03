using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;

namespace Ph.Tests.BasePackage.Helpers
{
    [TestClass()]
    public class SummaryHelperTests
    {
        private const string dummyParagraphs = "<p>First paragraph</p><p>Second paragraph</p>\n<h2>Third paragraph</h2>\n\n<div>Fourth paragraph</div>\n";

        /// <summary>
        /// Test getting paragraphs from HTML
        /// </summary>
        [TestMethod()]
        [DataRow(dummyParagraphs, 1, "<p>First paragraph</p>")]
        [DataRow(dummyParagraphs, 2, "<p>First paragraph</p><p>Second paragraph</p>")]
        [DataRow(dummyParagraphs, 3, "<p>First paragraph</p><p>Second paragraph</p><h2>Third paragraph</h2>")]
        public void GetParagraphFromHtml(string html, int paragraphs, string expected)
        {
            var result = SummaryHelper.GetParagraphsFromHtml(new HtmlString(html), paragraphs) ?? string.Empty.ToHtmlString();

            Assert.AreEqual(StringHelper.NormaliseLinebreaks(expected), StringHelper.NormaliseLinebreaks(result.ToHtmlString()));
        }

        /// <summary>
        /// Test getting the first paragraph from HTML
        /// </summary>
        [TestMethod()]
        [DataRow(dummyParagraphs, 1, "<p>First paragraph</p>")]
        public void GetFirstParagraphFromHtml(string html, int paragraphs, string expected)
        {
            var result = SummaryHelper.GetFirstParagraphFromHtml(new HtmlString(html));

            Assert.AreEqual(expected, result.ToString()?.Trim());

            result = SummaryHelper.GetParagraphsFromHtml(html, paragraphs);

            Assert.AreEqual(expected, result.ToString()?.Trim());
        }

        /// <summary>
        /// Test getting a summary from HTML as plain text
        /// </summary>
        [TestMethod()]
        [DataRow(dummyParagraphs, 16, "First paragraph")]
        [DataRow(dummyParagraphs, 35, "First paragraph Second paragraph")]
        [DataRow(dummyParagraphs, 30, "First paragraph Second…")]
        public void GetSummaryFromHtmlAsPlainText(string html, int target, string expected)
        {
            var result = SummaryHelper.GetSummaryFromHtmlAsPlainText(html, target, true);

            Assert.AreEqual(expected, result.ToString()?.Trim());
        }

        [TestMethod()]
        [DataRow("The quick brown fox jumped over the lazy dog. It was a very lazy dog! It was a fox.", 50, "The quick brown fox jumped over the lazy dog.")]
        [DataRow("The quick brown fox jumped over the lazy dog. It was a very lazy dog! It was a fox.", 15, "The quick brown…")]
        [DataRow("The quick brown fox jumped over the lazy dog.", -10, "")]
        public void GetFirstSentenceOrTruncate(string text, int maxLength, string expected)
        {
            var result = SummaryHelper.GetFirstSentenceOrTruncate(text, maxLength);

            Assert.AreEqual(expected, result.ToString()?.Trim());
        }

        [TestMethod()]
        [DataRow("The quick brown fox jumped over the lazy dog. It was a very lazy dog! It was a fox.", 50, "The quick brown fox jumped over the lazy dog. It…")]
        [DataRow("The quick brown fox jumped over the lazy dog. It was a very lazy dog! It was a fox.", 15, "The quick brown…")]
        [DataRow("The quick brown fox jumped over the lazy dog.", 500, "The quick brown fox jumped over the lazy dog.")]
        [DataRow("The quick brown fox jumped over the lazy dog.", -1, "")]
        public void GetSummaryFromPlainTextWithElipsis(string text, int maxLength, string expected)
        {
            var result = SummaryHelper.GetSummaryFromPlainText(text, maxLength, addEllipsis: true);

            Assert.AreEqual(expected, result.ToString()?.Trim());
        }

        [TestMethod()]
        [DataRow("The quick brown fox jumped over the lazy dog. It was a very lazy dog! It was a fox.", 50, "The quick brown fox jumped over the lazy dog. It")]
        [DataRow("The quick brown fox jumped over the lazy dog. It was a very lazy dog! It was a fox.", 15, "The quick brown")]
        [DataRow("The quick brown fox jumped over the lazy dog.", 500, "The quick brown fox jumped over the lazy dog.")]
        [DataRow("The quick brown fox jumped over the lazy dog.", -1, "")]
        public void GetSummaryFromPlainTextWithoutElipsis(string text, int maxLength, string expected)
        {
            var result = SummaryHelper.GetSummaryFromPlainText(text, maxLength, addEllipsis: false);

            Assert.AreEqual(expected, result.ToString()?.Trim());
        }
    }
}