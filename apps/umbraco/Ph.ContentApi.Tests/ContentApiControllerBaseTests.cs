using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Ph.ContentApi.Controllers;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;

namespace Ph.ContentApi.Tests
{
    /// <summary>
    /// Tests for the internal static helpers on <see cref="ContentApiControllerBase"/>
    /// that build the protected-content 401/403 response bodies (including the
    /// <c>redirectPath</c> field) without instantiating the abstract controller.
    /// </summary>
    [TestClass]
    public sealed class ContentApiControllerBaseTests
    {
        private const string ContentPath = "-1,1234,5678";

        [TestMethod]
        public void ResolveRedirectPath_NotLoggedIn_UsesLoginNodeId()
        {
            var entry = CreateEntry(loginNodeId: 100, noAccessNodeId: 200);
            var publicAccess = new Mock<IPublicAccessService>();
            publicAccess.Setup(x => x.GetEntryForContent(ContentPath)).Returns(entry);

            var urlProvider = new Mock<IPublishedUrlProvider>();
            urlProvider.Setup(x => x.GetUrl(100, UrlMode.Default, null, null)).Returns("/en/login");

            var content = CreateContent(ContentPath);

            var result = ContentApiControllerBase.ResolveRedirectPath(
                content, PublicAccessStatus.NotLoggedIn, publicAccess.Object, urlProvider.Object);

            Assert.AreEqual("/en/login", result);
        }

        [TestMethod]
        public void ResolveRedirectPath_AccessDenied_UsesNoAccessNodeId()
        {
            var entry = CreateEntry(loginNodeId: 100, noAccessNodeId: 200);
            var publicAccess = new Mock<IPublicAccessService>();
            publicAccess.Setup(x => x.GetEntryForContent(ContentPath)).Returns(entry);

            var urlProvider = new Mock<IPublishedUrlProvider>();
            urlProvider.Setup(x => x.GetUrl(200, UrlMode.Default, null, null)).Returns("/en/no-access");

            var content = CreateContent(ContentPath);

            var result = ContentApiControllerBase.ResolveRedirectPath(
                content, PublicAccessStatus.AccessDenied, publicAccess.Object, urlProvider.Object);

            Assert.AreEqual("/en/no-access", result);
        }

        [TestMethod]
        public void ResolveRedirectPath_NoEntry_ReturnsNull()
        {
            var publicAccess = new Mock<IPublicAccessService>();
            publicAccess.Setup(x => x.GetEntryForContent(ContentPath)).Returns((PublicAccessEntry?)null);

            var urlProvider = new Mock<IPublishedUrlProvider>(MockBehavior.Strict);

            var content = CreateContent(ContentPath);

            var result = ContentApiControllerBase.ResolveRedirectPath(
                content, PublicAccessStatus.NotLoggedIn, publicAccess.Object, urlProvider.Object);

            Assert.IsNull(result);
        }

        [TestMethod]
        public void ResolveRedirectPath_EmptyUrl_ReturnsNull()
        {
            var entry = CreateEntry(loginNodeId: 100, noAccessNodeId: 200);
            var publicAccess = new Mock<IPublicAccessService>();
            publicAccess.Setup(x => x.GetEntryForContent(ContentPath)).Returns(entry);

            var urlProvider = new Mock<IPublishedUrlProvider>();
            urlProvider.Setup(x => x.GetUrl(100, UrlMode.Default, null, null)).Returns(string.Empty);

            var content = CreateContent(ContentPath);

            var result = ContentApiControllerBase.ResolveRedirectPath(
                content, PublicAccessStatus.NotLoggedIn, publicAccess.Object, urlProvider.Object);

            Assert.IsNull(result);
        }

        [TestMethod]
        public void ResolveRedirectPath_HashUrl_ReturnsNull()
        {
            var entry = CreateEntry(loginNodeId: 100, noAccessNodeId: 200);
            var publicAccess = new Mock<IPublicAccessService>();
            publicAccess.Setup(x => x.GetEntryForContent(ContentPath)).Returns(entry);

            var urlProvider = new Mock<IPublishedUrlProvider>();
            urlProvider.Setup(x => x.GetUrl(100, UrlMode.Default, null, null)).Returns("#");

            var content = CreateContent(ContentPath);

            var result = ContentApiControllerBase.ResolveRedirectPath(
                content, PublicAccessStatus.NotLoggedIn, publicAccess.Object, urlProvider.Object);

            Assert.IsNull(result);
        }

        [TestMethod]
        public void BuildAccessProblem_NotLoggedIn_WithRedirectPath_Includes401AndRedirectPath()
        {
            var result = ContentApiControllerBase.BuildAccessProblem(
                PublicAccessStatus.NotLoggedIn, "/en/login");

            Assert.AreEqual(StatusCodes.Status401Unauthorized, result.StatusCode);
            var body = ToDictionary(result.Value);
            Assert.AreEqual("NOT_AUTHENTICATED", body["code"]);
            Assert.AreEqual("/en/login", body["redirectPath"]);
        }

        [TestMethod]
        public void BuildAccessProblem_AccessDenied_WithRedirectPath_Includes403AndRedirectPath()
        {
            var result = ContentApiControllerBase.BuildAccessProblem(
                PublicAccessStatus.AccessDenied, "/en/no-access");

            Assert.AreEqual(StatusCodes.Status403Forbidden, result.StatusCode);
            var body = ToDictionary(result.Value);
            Assert.AreEqual("ACCESS_DENIED", body["code"]);
            Assert.AreEqual("/en/no-access", body["redirectPath"]);
        }

        [TestMethod]
        public void BuildAccessProblem_NullRedirectPath_OmitsField()
        {
            var result = ContentApiControllerBase.BuildAccessProblem(
                PublicAccessStatus.NotLoggedIn, redirectPath: null);

            Assert.AreEqual(StatusCodes.Status401Unauthorized, result.StatusCode);
            var body = ToDictionary(result.Value);
            Assert.AreEqual("NOT_AUTHENTICATED", body["code"]);
            Assert.IsFalse(body.ContainsKey("redirectPath"), "redirectPath should be omitted when null.");
        }

        private static IPublishedContent CreateContent(string path)
        {
            var content = new Mock<IPublishedContent>();
            content.SetupGet(x => x.Path).Returns(path);
            return content.Object;
        }

        private static PublicAccessEntry CreateEntry(int loginNodeId, int noAccessNodeId)
        {
            // PublicAccessEntry ctor: (Guid id, int protectedNodeId, int loginNodeId, int noAccessNodeId, IEnumerable<PublicAccessRule>)
            return new PublicAccessEntry(
                Guid.NewGuid(),
                1,
                loginNodeId,
                noAccessNodeId,
                new List<PublicAccessRule>());
        }

        private static IDictionary<string, object?> ToDictionary(object? value)
        {
            // Anonymous object — copy public properties into a dictionary for assertion.
            if (value is null)
            {
                return new Dictionary<string, object?>();
            }

            var dict = new Dictionary<string, object?>();
            foreach (var prop in value.GetType().GetProperties())
            {
                dict[prop.Name] = prop.GetValue(value);
            }
            return dict;
        }
    }
}
