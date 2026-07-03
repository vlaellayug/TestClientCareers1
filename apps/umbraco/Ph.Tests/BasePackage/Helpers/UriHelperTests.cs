using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Routing;
using Moq;

namespace Ph.Tests.BasePackage.Helpers
{
    [TestClass]
    public class UriHelperTests
    {
        [TestMethod]
        public void GetBaseUrlForSiteFromHttpContext_ReturnsCorrectBaseUrl()
        {
            // Arrange
            var mockRequest = new Mock<HttpRequest>();

            // Mock the properties that GetDisplayUrl() uses to build the URL
            mockRequest.Setup(r => r.Scheme).Returns("https");
            mockRequest.Setup(r => r.Host).Returns(new HostString("www.example.com"));
            mockRequest.Setup(r => r.PathBase).Returns(PathString.Empty);
            mockRequest.Setup(r => r.Path).Returns("/home/index");
            mockRequest.Setup(r => r.QueryString).Returns(QueryString.Empty);

            var mockContext = new Mock<HttpContext>();
            mockContext.Setup(c => c.Request).Returns(mockRequest.Object);

            // Act
            string baseUrl = Ph.BasePackage.Helpers.UriHelper.GetBaseUrlForSite(mockContext.Object);

            // Assert
            Assert.AreEqual("https://www.example.com", baseUrl);
        }

        [TestMethod]
        public void GetBaseUrlForSiteFromHttpContext_ReturnsCorrectBaseUrlWithoutQueryString()
        {
            // Arrange
            var mockRequest = new Mock<HttpRequest>();

            // Mock the properties that GetDisplayUrl() uses to build the URL
            mockRequest.Setup(r => r.Scheme).Returns("https");
            mockRequest.Setup(r => r.Host).Returns(new HostString("www.example.com"));
            mockRequest.Setup(r => r.PathBase).Returns(PathString.Empty);
            mockRequest.Setup(r => r.Path).Returns("/home/index");
            mockRequest.Setup(r => r.QueryString).Returns(QueryString.Create("page", "1"));

            var mockContext = new Mock<HttpContext>();
            mockContext.Setup(c => c.Request).Returns(mockRequest.Object);

            // Act
            string baseUrl = Ph.BasePackage.Helpers.UriHelper.GetBaseUrlForSite(mockContext.Object);

            // Assert
            Assert.AreEqual("https://www.example.com", baseUrl);
        }

        [TestMethod]
        public void GetBaseUrlForSiteFromHttpContext_ReturnsCorrectBaseUrlForIp()
        {
            // Arrange
            var mockRequest = new Mock<HttpRequest>();

            // Mock the properties that GetDisplayUrl() uses to build the URL
            mockRequest.Setup(r => r.Scheme).Returns("https");
            mockRequest.Setup(r => r.Host).Returns(new HostString("127.0.0.1"));
            mockRequest.Setup(r => r.PathBase).Returns(PathString.Empty);
            mockRequest.Setup(r => r.Path).Returns("/home/index");
            mockRequest.Setup(r => r.QueryString).Returns(QueryString.Empty);

            var mockContext = new Mock<HttpContext>();
            mockContext.Setup(c => c.Request).Returns(mockRequest.Object);

            // Act
            string baseUrl = Ph.BasePackage.Helpers.UriHelper.GetBaseUrlForSite(mockContext.Object);

            // Assert
            Assert.AreEqual("https://127.0.0.1", baseUrl);
        }

        [TestMethod]
        public void GetBaseUrlForSiteFromHttpContext_ReturnsCorrectBaseUrlWithPort()
        {
            // Arrange
            var mockRequest = new Mock<HttpRequest>();

            // Mock the properties that GetDisplayUrl() uses to build the URL
            mockRequest.Setup(r => r.Scheme).Returns("https");
            mockRequest.Setup(r => r.Host).Returns(new HostString("www.example.com", 5001));
            mockRequest.Setup(r => r.PathBase).Returns(PathString.Empty);
            mockRequest.Setup(r => r.Path).Returns("/home/index");
            mockRequest.Setup(r => r.QueryString).Returns(QueryString.Empty);

            var mockContext = new Mock<HttpContext>();
            mockContext.Setup(c => c.Request).Returns(mockRequest.Object);

            // Act
            string baseUrl = Ph.BasePackage.Helpers.UriHelper.GetBaseUrlForSite(mockContext.Object);

            // Assert
            Assert.AreEqual("https://www.example.com:5001", baseUrl);
        }

        [TestMethod]
        public void GetBaseUrlForSitFromRequest_ReturnsCorrectBaseUrlWithPort()
        {
            // Arrange
            var mockRequest = new Mock<HttpRequest>();

            // Mock the properties that GetDisplayUrl() uses to build the URL
            mockRequest.Setup(r => r.Scheme).Returns("https");
            mockRequest.Setup(r => r.Host).Returns(new HostString("www.example.com", 5001));
            mockRequest.Setup(r => r.PathBase).Returns(PathString.Empty);
            mockRequest.Setup(r => r.Path).Returns("/home/index");
            mockRequest.Setup(r => r.QueryString).Returns(QueryString.Empty);

            var mockContext = new Mock<HttpContext>();
            mockContext.Setup(c => c.Request).Returns(mockRequest.Object);

            // Act
            string baseUrl = Ph.BasePackage.Helpers.UriHelper.GetBaseUrlForSite(mockContext.Object.Request);

            // Assert
            Assert.AreEqual("https://www.example.com:5001", baseUrl);
        }

        /// <summary>
        /// Tests the ResolveRedirectUrl method with various URL scenarios.
        /// </summary>
        /// <param name="currentUrl">The current full URL.</param>
        /// <param name="redirectUrl">The redirect URL, which may be relative.</param>
        /// <param name="expectedUrl">The expected resolved absolute redirect URL.</param>
        [TestMethod]
        [DataRow("https://www.example.com/page", "//www.example.com/page", "//www.example.com/page")]
        [DataRow("https://www.example.com/page", "/newpage", "/newpage")]
        [DataRow("https://www.example.com/page", "https://www.example.com/about", "https://www.example.com/about")]
        [DataRow("https://www.example.com/page", "http://www.example.com/contact", "http://www.example.com/contact")]
        [DataRow("https://www.example.com/page/subpage", "details", "https://www.example.com/page/details")]
        [DataRow("https://www.example.com/page", "", "/")]
        [DataRow("https://www.example.com", "/home", "/home")]
        [DataRow("https://www.example.com", "home", "https://www.example.com/home")]
        [DataRow("https://www.example.com/path", null, "/")]
        [DataRow("https://www.example.com/path", "relative/path", "https://www.example.com/relative/path")]
        [DataRow("https://www.example.com", "subdir/page", "https://www.example.com/subdir/page")]
        [DataRow("https://www.example.com/path/", "anotherpage", "https://www.example.com/path/anotherpage")]
        [DataRow("https://www.example.com/path/to/resource", "/absolute/path", "/absolute/path")]
        [DataRow("https://www.example.com/path/to/resource", "https://www.anotherdomain.com/newpage", "https://www.anotherdomain.com/newpage")]
        [DataRow("https://www.example.com/shop/item", "../home", "https://www.example.com/shop/../home")]
        public void ResolveRedirectUrl_ShouldReturnExpectedUrl(string currentUrl, string redirectUrl, string expectedUrl)
        {
            // Act
            string result = Ph.BasePackage.Helpers.UriHelper.ResolveRedirectUrl(currentUrl, redirectUrl);

            // Assert
            Assert.AreEqual(expectedUrl, result, $"Failed for Current URL: '{currentUrl}' Redirect URL: '{redirectUrl}'");
        }

        /// <summary>
        /// Tests the GetPathFromUrl method with various URL scenarios.
        /// </summary>
        /// <param name="url">The URL string.</param>
        /// <param name="expectedPath">The expected path component of the URL.</param>
        [TestMethod]
        [DataRow("https://www.example.com", "/")]
        [DataRow("https://www.example.com/", "/")]
        [DataRow("https://www.example.com/home", "/home")]
        [DataRow("https://www.example.com/home/", "/home/")]
        [DataRow("https://www.example.com/home?query=param", "/home?query=param")]
        [DataRow("https://www.example.com/home#section", "/home#section")]
        [DataRow("https://www.example.com/home/?query=param#section", "/home/?query=param#section")]
        [DataRow("http://www.example.com/about/us", "/about/us")]
        [DataRow("https://www.example.com/über-uns", "/über-uns")]
        [DataRow("https://www.example.com/mañana", "/mañana")]
        [DataRow("https://www.example.com:8080/dashboard", "/dashboard")]
        [DataRow("https://www.example.com/dashboard", "/dashboard")]
        [DataRow("https://www.example.com/path/to/resource?query=1#frag", "/path/to/resource?query=1#frag")]
        [DataRow("invalidurl", "/")]
        [DataRow("", "/")]
        [DataRow(null, "/")]
        [DataRow("ftp://www.example.com/resource", "/resource")]
        [DataRow("mailto:someone@example.com", "/")]
        [DataRow("tel:+1234567890", "/")]
        [DataRow("https://www.example.com/path/to/page/", "/path/to/page/")]
        [DataRow("https://www.example.com/path/to/page/subpage", "/path/to/page/subpage")]
        public void GetPathFromUrl_ShouldReturnExpectedPath(string url, string expectedPath)
        {
            // Act
            string result = Ph.BasePackage.Helpers.UriHelper.GetPathFromUrl(url);

            // Assert
            Assert.AreEqual(expectedPath, result, $"Failed for URL: '{url}'");
        }
    }
}