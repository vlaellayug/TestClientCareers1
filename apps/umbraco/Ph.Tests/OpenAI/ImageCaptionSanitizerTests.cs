using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ph.OpenAI.Services;

namespace Ph.Tests.OpenAI
{
    [TestClass]
    public sealed class ImageCaptionSanitizerTests
    {
        [TestMethod]
        public void Sanitize_TrimsWhitespaceAndQuotes()
        {
            string result = ImageCaptionSanitizer.Sanitize("  \"A person standing in an office\"  ");

            Assert.AreEqual("A person standing in an office", result);
        }

        [TestMethod]
        public void Sanitize_ReturnsEmptyForWhitespace()
        {
            string result = ImageCaptionSanitizer.Sanitize("   ");

            Assert.AreEqual(string.Empty, result);
        }

        [TestMethod]
        public void Sanitize_ReturnsEmptyForApologyStyleResponses()
        {
            string result = ImageCaptionSanitizer.Sanitize("Sorry, I cannot determine the image contents.");

            Assert.AreEqual(string.Empty, result);
        }
    }
}
