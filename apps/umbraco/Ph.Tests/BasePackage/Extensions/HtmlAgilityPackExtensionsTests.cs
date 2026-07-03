using HtmlAgilityPack;
using Lucene.Net.Util;
using Ph.BasePackage.Extensions;

namespace Ph.Tests.BasePackage.Extensions
{
    [TestClass]
    public class HtmlAgilityPackExtensionsTests
    {
        #region Helper Methods

        /// <summary>
        /// Loads an HTML string into an HtmlDocument.
        /// </summary>
        /// <param name="html">The HTML string.</param>
        /// <returns>The loaded HtmlDocument.</returns>
        private static HtmlDocument LoadHtml(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            return doc;
        }

        /// <summary>
        /// Converts the HtmlDocument back to a string.
        /// </summary>
        /// <param name="doc">The HtmlDocument.</param>
        /// <returns>The HTML string.</returns>
        private static string GetHtml(HtmlDocument doc)
        {
            return doc.DocumentNode.OuterHtml;
        }

        #endregion

        #region RemoveUnwantedTags Tests

        [TestMethod]
        public void RemoveUnwantedTags_RemovesSpecifiedTagsButKeepsContent()
        {
            // Arrange
            string html = "<div>Hello <strong>World</strong>!</div>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveUnwantedTags("strong");

            // Assert
            string expected = "<div>Hello World!</div>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveUnwantedTags_NoTagsToRemove_DocumentUnchanged()
        {
            // Arrange
            string html = "<div>Hello <span>World!</span></div>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveUnwantedTags("script", "style");

            // Assert
            string expected = "<div>Hello <span>World!</span></div>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveUnwantedTags_MultipleTagsRemoved()
        {
            // Arrange
            string html = "<div><p>Hello <strong>world</strong></p></div>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveUnwantedTags("strong", "p");

            // Assert
            string expected = "<div>Hello world</div>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        #endregion

        #region RemoveAttributes Tests

        [TestMethod]
        public void RemoveAttributes_RemovesSpecifiedAttributes()
        {
            // Arrange
            string html = "<div class=\"container\" style=\"color:red;\" data-info=\"test\">Content</div>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttributes("class", "data-info");

            // Assert
            string expected = "<div style=\"color:red;\">Content</div>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveAttributes_NoAttributesSpecified_NoChange()
        {
            // Arrange
            string html = "<div class=\"container\">Content</div>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttributes(null!);

            // Assert
            string expected = "<div class=\"container\">Content</div>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveAttributes_EmptyAttributesArray_NoChange()
        {
            // Arrange
            string html = "<div class=\"container\">Content</div>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttributes();

            // Assert
            string expected = "<div class=\"container\">Content</div>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        #endregion

        #region RemoveAllAttributes Tests

        [TestMethod]
        public void RemoveAllAttributes_RemovesAllAttributes()
        {
            // Arrange
            string html = "<a href=\"http://example.com\" class=\"link\">Click Here</a>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAllAttributes();

            // Assert
            string expected = "<a>Click Here</a>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveAllAttributes_WithAllowedAttributes_RetainsAllowed()
        {
            // Arrange
            string html = "<img src=\"image.jpg\" alt=\"Image\" width=\"100\">";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAllAttributes("src", "alt");

            // Assert
            string expected = "<img src=\"image.jpg\" alt=\"Image\">";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveAllAttributes_WithAllowedAttributes_RemovesOthers()
        {
            // Arrange
            string html = "<img src=\"image.jpg\" alt=\"Image\" width=\"100\">";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAllAttributes("src");

            // Assert
            string expected = "<img src=\"image.jpg\">";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        #endregion

        #region RemoveAttribute Tests

        [TestMethod]
        public void RemoveAttribute_RemovesSpecifiedAttribute()
        {
            // Arrange
            string html = "<p style=\"font-size:14px;\" class=\"text\">Paragraph</p>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttribute("style");

            // Assert
            string expected = "<p class=\"text\">Paragraph</p>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveAttribute_AttributeNotPresent_NoChange()
        {
            // Arrange
            string html = "<p class=\"text\">Paragraph</p>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttribute("style");

            // Assert
            string expected = "<p class=\"text\">Paragraph</p>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveAttribute_EmptyAttributeName_NoChange()
        {
            // Arrange
            string html = "<p class=\"text\">Paragraph</p>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttribute(string.Empty);

            // Assert
            string expected = "<p class=\"text\">Paragraph</p>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        #endregion

        #region RemoveAttributesFromNode Tests

        [TestMethod]
        public void RemoveAttributesFromNode_RemovesSpecifiedAttributesFromTag()
        {
            // Arrange
            string html = "<a href=\"http://example.com\" title=\"Example\">Link</a>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttributesFromNode("a", "title");

            // Assert
            string expected = "<a href=\"http://example.com\">Link</a>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveAttributesFromNode_TagNotPresent_NoChange()
        {
            // Arrange
            string html = "<div class=\"container\">Content</div>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttributesFromNode("a", "href");

            // Assert
            string expected = "<div class=\"container\">Content</div>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveAttributesFromNode_NoAttributesSpecified_NoChange()
        {
            // Arrange
            string html = "<a href=\"http://example.com\">Link</a>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttributesFromNode("a", null!);

            // Assert
            string expected = "<a href=\"http://example.com\">Link</a>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        #endregion

        #region RemoveAttributeFromNode Tests

        [TestMethod]
        public void RemoveAttributeFromNode_RemovesSpecifiedAttributeFromTag()
        {
            // Arrange
            string html = "<img src=\"image.jpg\" alt=\"Image\">";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttributeFromNode("img", "alt");

            // Assert
            string expected = "<img src=\"image.jpg\">";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveAttributeFromNode_TagWithNoAttribute_NoChange()
        {
            // Arrange
            string html = "<img src=\"image.jpg\">";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttributeFromNode("img", "alt");

            // Assert
            string expected = "<img src=\"image.jpg\">";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void RemoveAttributeFromNode_TagNotPresent_NoChange()
        {
            // Arrange
            string html = "<div>Content</div>";
            var doc = LoadHtml(html);

            // Act
            doc.RemoveAttributeFromNode("img", "src");

            // Assert
            string expected = "<div>Content</div>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        #endregion

        #region GetNodesWithAttribute Tests

        [TestMethod]
        public void GetNodesWithAttribute_ReturnsNodesContainingAttribute()
        {
            // Arrange
            string html = @"
        <div class=""container"">
            <a href=""http://example.com"">Link</a>
            <img src=""image.jpg"" alt=""Image"" />
            <span>Text</span>
        </div>";
            var doc = LoadHtml(html);
            var nodes = doc.DocumentNode.Descendants().Where(n => n.NodeType == HtmlNodeType.Element).ToList();

            // Act
            var result = new HtmlNodeCollection(null);
            result.AddRange(nodes);
            var filteredNodes = result.GetNodesWithAttribute("href").ToList();

            // Assert
            Assert.HasCount(1, filteredNodes);
            Assert.AreEqual("a", filteredNodes[0].Name);
            Assert.AreEqual("http://example.com", filteredNodes[0].Attributes["href"].Value);
        }

        [TestMethod]
        public void GetNodesWithAttribute_NoNodesWithAttribute_ReturnsEmpty()
        {
            // Arrange
            string html = "<div>Content</div>";
            var doc = LoadHtml(html);
            var nodes = doc.DocumentNode.Descendants().Where(n => n.NodeType == HtmlNodeType.Element).ToList();

            // Act
            var result = new HtmlNodeCollection(null);
            result.AddRange(nodes);
            var filteredNodes = result.GetNodesWithAttribute("href").ToList();

            // Assert
            Assert.IsEmpty(filteredNodes);
        }

        [TestMethod]
        public void GetNodesWithAttribute_MultipleNodesWithAttribute_ReturnsAllMatching()
        {
            // Arrange
            string html = @"
                <a href=""http://example.com"">Link1</a>
                <a href=""http://example.org"">Link2</a>
                <img src=""image.jpg"" alt=""Image"" />";
            var doc = LoadHtml(html);
            var nodes = doc.DocumentNode.Descendants().Where(n => n.NodeType == HtmlNodeType.Element).ToList();

            // Act
            var result = new HtmlNodeCollection(null);
            result.AddRange(nodes);
            var filteredNodes = result.GetNodesWithAttribute("href").ToList();

            // Assert
            Assert.HasCount(2, filteredNodes);
            Assert.IsTrue(filteredNodes.All(n => n.Name == "a"));
        }

        #endregion

        #region RemoveTagsFromNode Tests

        [TestMethod]
        public void RemoveTagsFromNode_NoBlacklistedTags_NoChange()
        {
            // Arrange
            string html = "<div><p>Paragraph</p></div>";
            var doc = LoadHtml(html);
            var divNode = doc.DocumentNode.SelectSingleNode("//div");

            // Act
            var updatedNode = divNode.RemoveTagsFromNode(new List<string> { "script" });

            // Assert
            string expectedInnerHtml = "<p>Paragraph</p>";
            Assert.AreEqual(expectedInnerHtml, updatedNode.InnerHtml.Trim());
        }

        #endregion

        #region ReplaceTag Tests

        [TestMethod]
        public void ReplaceTag_ReplacesSpecifiedTagWithReplacement()
        {
            // Arrange
            string html = "<b>Bold Text</b>";
            var doc = LoadHtml(html);

            // Act
            doc.ReplaceTag("b", "strong");

            // Assert
            string expected = "<strong>Bold Text</strong>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void ReplaceTag_MultipleTagsReplaced()
        {
            // Arrange
            string html = "<b>Bold</b> and <b>Strong</b>";
            var doc = LoadHtml(html);

            // Act
            doc.ReplaceTag("b", "strong");

            // Assert
            string expected = "<strong>Bold</strong> and <strong>Strong</strong>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        [TestMethod]
        public void ReplaceTag_TagNotPresent_NoChange()
        {
            // Arrange
            string html = "<i>Italic</i>";
            var doc = LoadHtml(html);

            // Act
            doc.ReplaceTag("b", "strong");

            // Assert
            string expected = "<i>Italic</i>";
            Assert.AreEqual(expected, GetHtml(doc));
        }

        #endregion
    }
}
