using Ph.Rest;

namespace Ph.Tests.RestClient
{
    [TestClass()]
    public class UriPathTests
    {
        [TestMethod]
        public void BuildUriPath_HandlesMessySlashes()
        {
            string path = RestClientBase.BuildUriPath("/api/v1/", "/users/", "123");
            Assert.AreEqual("/api/v1/users/123", path);
        }

        [TestMethod]
        public void BuildUriPath_EncodesSpecialCharacters()
        {
            // Tests that characters like / and # are encoded to prevent path breaking
            string path = RestClientBase.BuildUriPath("/api/", "search", "category/tags", "#dotnet");

            // category/tags -> category%2Ftags
            // #dotnet -> %23dotnet
            Assert.AreEqual("/api/search/category%2Ftags/%23dotnet", path);
        }

        [TestMethod]
        public void BuildUriPath_SkipsNullOrEmptySegments()
        {
            // Tests the .Where(p => !string.IsNullOrEmpty(p)) logic
            string path = RestClientBase.BuildUriPath("/api", "", null!, "v1", "users");

            Assert.AreEqual("/api/v1/users", path);
        }

        [TestMethod]
        public void BuildUriPath_NoParameters_ReturnsOriginalPath()
        {
            string path = RestClientBase.BuildUriPath("/api/status");
            Assert.AreEqual("/api/status", path);
        }

        [TestMethod]
        public void BuildUriPath_ParameterIsJustASlash()
        {
            // Tests that a param that is ONLY a slash is treated as empty/useless
            string path = RestClientBase.BuildUriPath("/api", "/", "users");
            Assert.AreEqual("/api/users", path);
        }

        [TestMethod]
        public void BuildUriPath_AppendsSegmentsCorrectly()
        {
            // If you change 'private static' to 'public static' in RestClientBase:
            var result = RestClientBase.BuildUriPath("base", "one", "two");

            Assert.AreEqual("base/one/two", result);
        }
    }
}
