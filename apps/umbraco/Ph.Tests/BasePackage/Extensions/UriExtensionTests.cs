using Ph.BasePackage.Extensions;

namespace Ph.Tests.BasePackage.Extensions
{
    [TestClass]
    public class UriExtensionsTests
    {
        /// <summary>
        /// Tests combining absolute URLs without queries.
        /// </summary>
        [TestMethod]
        [DataRow("http://example.com", "path", "http://example.com/path")]
        [DataRow("http://example.com/", "/path", "http://example.com/path")]
        [DataRow("https://example.com/api", "v1/resource", "https://example.com/api/v1/resource")]
        [DataRow("https://example.com/api/", "/v1/resource", "https://example.com/api/v1/resource")]
        public void Combine_AbsoluteUrl_WithoutQuery_ReturnsExpected(string baseUrl, string path, string expected)
        {
            // Arrange
            Uri baseUri = new(baseUrl, UriKind.Absolute);

            // Act
            string result = baseUri.Combine(path);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests combining absolute URLs with queries.
        /// </summary>
        [TestMethod]
        [DataRow("http://example.com/page?query=1", "path", "http://example.com/page/path?query=1")]
        [DataRow("http://example.com/page/?query=1", "/path", "http://example.com/page/path?query=1")]
        [DataRow("https://example.com/api?version=2", "v1/resource", "https://example.com/api/v1/resource?version=2")]
        [DataRow("https://example.com/api/?version=2", "/v1/resource", "https://example.com/api/v1/resource?version=2")]
        public void Combine_AbsoluteUrl_WithQuery_ReturnsExpected(string baseUrl, string path, string expected)
        {
            // Arrange
            Uri baseUri = new(baseUrl, UriKind.Absolute);

            // Act
            string result = baseUri.Combine(path);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests combining relative URLs.
        /// </summary>
        [TestMethod]
        [DataRow("relative/path", "subpath", "relative/path/subpath")]
        [DataRow("relative/path/", "/subpath", "relative/path/subpath")]
        [DataRow("another/relative", "deep/nested/path", "another/relative/deep/nested/path")]
        [DataRow("another/relative/", "/deep/nested/path", "another/relative/deep/nested/path")]
        public void Combine_RelativeUrl_ReturnsExpected(string baseUrl, string path, string expected)
        {
            // Arrange
            Uri baseUri = new(baseUrl, UriKind.Relative);

            // Act
            string result = baseUri.Combine(path);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests combining URLs when the path is null or empty.
        /// </summary>
        [TestMethod]
        [DataRow("http://example.com/page", null, "http://example.com/page")]
        [DataRow("http://example.com/page/", "", "http://example.com/page/")]
        [DataRow("relative/path", null, "relative/path")]
        [DataRow("relative/path/", "", "relative/path/")]
        public void Combine_NullOrEmptyPath_ReturnsBaseUrl(string baseUrl, string path, string expected)
        {
            // Arrange
            Uri baseUri = new(baseUrl, UriKind.RelativeOrAbsolute);

            // Act
            string result = baseUri.Combine(path);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests combining URLs with non-default ports.
        /// </summary>
        [TestMethod]
        [DataRow("http://example.com:8080", "path", "http://example.com:8080/path")]
        [DataRow("http://example.com:8080/", "/path", "http://example.com:8080/path")]
        [DataRow("https://example.com:4433/api", "v1/resource", "https://example.com:4433/api/v1/resource")]
        [DataRow("https://example.com:4433/api/", "/v1/resource", "https://example.com:4433/api/v1/resource")]
        [DataRow("http://example.com:8080/page?query=1", "path", "http://example.com:8080/page/path?query=1")]
        [DataRow("https://example.com:4433/api?version=2", "v1/resource", "https://example.com:4433/api/v1/resource?version=2")]
        public void Combine_WithNonDefaultPort_ReturnsExpected(string baseUrl, string path, string expected)
        {
            // Arrange
            Uri baseUri = new(baseUrl, UriKind.Absolute);

            // Act
            string result = baseUri.Combine(path);

            // Assert
            Assert.AreEqual(expected, result);
        }

        /// <summary>
        /// Tests combining URLs with various schemes.
        /// </summary>
        [TestMethod]
        [DataRow("ftp://example.com", "files", "ftp://example.com/files")]
        [DataRow("ftp://example.com/", "/files", "ftp://example.com/files")]
        [DataRow("mailto:user@example.com", "profile", "mailto:user@example.com/profile")]
        [DataRow("mailto:user@example.com/", "/profile", "mailto:user@example.com/profile")]
        public void Combine_VariousSchemes_ReturnsExpected(string baseUrl, string path, string expected)
        {
            // Arrange
            Uri baseUri = new(baseUrl, UriKind.Absolute);

            // Act
            string result = baseUri.Combine(path);

            // Assert
            Assert.AreEqual(expected, result);
        }
    }
}
