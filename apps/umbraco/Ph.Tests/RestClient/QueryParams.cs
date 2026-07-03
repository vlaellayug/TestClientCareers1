using Microsoft.Extensions.Primitives;
using Ph.Rest;

namespace Ph.Tests.RestClient
{
    [TestClass()]
    public class QueryParams
    {
        private Dictionary<string, StringValues> queryStringCollection = [];

        private readonly string[] testLocations = ["london", "liverpool", "new york"];

        [TestInitialize]
        public virtual void SetUp()
        {
            queryStringCollection = new()
            {
                { "search", "search term" },
                { "page", "1" },
                { "location", new StringValues(testLocations) },
                { "category", "category one" },
                { "double", "10.123456" },
                { "debug", true.ToString() }
            };
        }

        /// <summary>
        /// Test building query params
        /// </summary>
        [TestMethod()]
        public void BuildUriQueryParameters_Collection_Large()
        {
            string path = RestClientBase.BuildUriQueryParameters("/api/v1/", queryStringCollection);
            const string expected = "/api/v1/?search=search%20term&page=1&location=london&location=liverpool&location=new%20york&category=category%20one&double=10.123456&debug=True";
            Assert.AreEqual(expected, path);
        }

        /// <summary>
        /// Test building query params with no slash
        /// </summary>
        [TestMethod()]
        public void BuildUriQueryParameters_Collection_NoSlash()
        {
            string path = RestClientBase.BuildUriQueryParameters("/api/endpoint", queryStringCollection);
            const string expected = "/api/endpoint?search=search%20term&page=1&location=london&location=liverpool&location=new%20york&category=category%20one&double=10.123456&debug=True";
            Assert.AreEqual(expected, path);
        }

        /// <summary>
        /// Test building query params
        /// </summary>
        [TestMethod()]
        public void BuildUriQueryParameters_Collection_Small()
        {
            Dictionary<string, StringValues> qs = new()
            {
                { "page", "1" },
            };

            string path = RestClientBase.BuildUriQueryParameters("/api/v1/", qs);
            const string expected = "/api/v1/?page=1";
            Assert.AreEqual(expected, path);
        }

        /// <summary>
        /// Test building query params with no slash
        /// </summary>
        [TestMethod()]
        public void BuildUriQueryParameters_CollectionSmall_NoSlash()
        {
            Dictionary<string, StringValues> qs = new()
            {
                { "page", "1" },
            };

            string path = RestClientBase.BuildUriQueryParameters("endpoint", qs);
            const string expected = "endpoint?page=1";
            Assert.AreEqual(expected, path);
        }

        /// <summary>
        /// Test building query params with empty collection
        /// </summary>
        [TestMethod()]
        public void BuildUriQueryParameters_Empty()
        {
            string path = RestClientBase.BuildUriQueryParameters("/api/v1/", null);
            const string expected = "/api/v1/";
            Assert.AreEqual(expected, path);
        }

        [TestMethod]
        public void BuildUriQueryParameters_AppendsToExistingQuery()
        {
            // Case: Path already has a query string
            var qs = new Dictionary<string, StringValues> { { "b", "2" } };
            string path = RestClientBase.BuildUriQueryParameters("/api/data?a=1", qs);

            // QueryHelpers is smart enough to use '&' instead of '?'
            Assert.AreEqual("/api/data?a=1&b=2", path);
        }

        [TestMethod]
        public void BuildUriQueryParameters_HandlesComplexCharacters()
        {
            var qs = new Dictionary<string, StringValues> { { "tag", "#dotnet&csharp" } };
            string path = RestClientBase.BuildUriQueryParameters("/api", qs);

            // Ensure # and & are properly encoded
            Assert.AreEqual("/api?tag=%23dotnet%26csharp", path);
        }

        [TestMethod]
        public void BuildUriQueryParameters_NullOrEmptyValue()
        {
            var qs = new Dictionary<string, StringValues> { { "key", "" } };
            string path = RestClientBase.BuildUriQueryParameters("/api", qs);

            // Most standard helpers will output 'key=' 
            Assert.AreEqual("/api?key=", path);
        }

        [TestMethod]
        public void BuildUriQueryParameters_DuplicateKeysInDictionary()
        {
            // While Dictionary keys must be unique, StringValues can hold multiple items
            // This tests your "location" logic from your original code
            var qs = new Dictionary<string, StringValues> {
                { "id", new StringValues(["101", "102"]) }
            };
            string path = RestClientBase.BuildUriQueryParameters("/api", qs);

            Assert.AreEqual("/api?id=101&id=102", path);
        }

        [TestMethod]
        public void BuildUriQueryParameters_MultipleValues_CreatesCorrectQueryString()
        {
            // Arrange
            var dict = new Dictionary<string, StringValues>()
            {
                { "filter", new StringValues(["A", "B"]) },
                { "single", "X" }
            };

            // Act
            var result = RestClientBase.BuildUriQueryParameters("endpoint", dict);

            // Assert
            Assert.StartsWith("endpoint?", result);
            Assert.Contains("filter=A&filter=B", result);
            Assert.Contains("single=X", result);
        }
    }
}
