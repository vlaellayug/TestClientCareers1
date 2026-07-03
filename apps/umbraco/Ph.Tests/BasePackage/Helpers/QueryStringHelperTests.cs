using System.Collections.Specialized;
using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Ph.BasePackage.Helpers;
using Ph.JobsBoard.Search;

namespace Ph.Tests.BasePackage.Helpers
{
    /// <summary>
    /// Test for the <see cref="QueryStringHelper"/>
    /// </summary>
    [TestClass()]
    public class QueryStringHelperTests
    {
        private Dictionary<string, StringValues> queryStringCollection = [];

        private readonly string[] testLocations = ["london", "liverpool", "new york"];

        private readonly string testQueryString = "?search=search+term&page=1&debug=true&location=london&location=liverpool&location=new+york";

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
        /// Test basic string retrieval
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_StringParsing()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            Assert.AreEqual("search term", qs.Value("search"));

            Assert.AreEqual("category one", qs.Value("category"));

            Assert.IsNull(qs.Value("banana"));
        }

        /// <summary>
        /// Test creating from a string
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_StringParsing_FromString()
        {
            var qs = new QueryStringHelper(testQueryString);

            Assert.AreEqual("search term", qs.Value("search"));

            Assert.AreEqual(1, qs.Value<int>("page"));

            Assert.IsTrue(qs.Value<bool>("debug"));

            var locations = qs.Values("location").ToList();

            CollectionAssert.AreEqual(testLocations, locations);
        }


        /// <summary>
        /// Test creating from an empty string
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_StringParsing_FromEmptyString()
        {
            var qs = new QueryStringHelper(string.Empty);

            var flattened = qs.ToString();

            Assert.AreEqual(flattened, String.Empty);
        }

        /// <summary>
        /// Test creating from the MS QueryString class
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_StringParsing_FromQueryStringClass()
        {
            QueryString query = QueryString.Create(queryStringCollection);

            QueryStringHelper qs = new(query);

            Assert.AreEqual("search term", qs.Value("search"));

            Assert.AreEqual(1, qs.Value<int>("page"));

            Assert.IsTrue(qs.Value<bool>("debug"));

            var locations = qs.Values("location").ToList();

            CollectionAssert.AreEqual(testLocations, locations);
        }

        /// <summary>
        /// Test using generic conversions
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_Generics()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            Assert.AreEqual(1, qs.Value<int>("page"));

            Assert.IsTrue(qs.Value<bool>("debug"));

            Assert.AreEqual(10.123456, qs.Value<double>("double"));
        }

        /// <summary>
        /// Test using nullable variables
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_Nullable()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            Assert.AreEqual(1, qs.NullableValue<int>("page"));

            Assert.IsNull(qs.NullableValue<int>("doesntexit"));
        }

        /// <summary>
        /// Test with one key having multiple values
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_MultipleKeys()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            Assert.AreEqual("london,liverpool,new york", qs.Value("location"));

            var locations = qs.Values("location").ToList();

            CollectionAssert.AreEqual(testLocations, locations);
        }

        /// <summary>
        /// Test falling back to a default value
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_DefaultFallbacks()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            Assert.AreEqual("default string", qs.Value("missing", "default string"));

            Assert.AreEqual(1, qs.Value<int>("missing", 1));

            Assert.IsFalse(qs.Value<bool>("missing"));

            Assert.AreEqual(0, qs.Value<int>("missing"));

            Assert.AreEqual(0, qs.Value<int>("search"));

            Assert.AreEqual(999, qs.Value<int>("search", 999));
        }

        /// <summary>
        /// Test passing a func to perform the parsing
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_Func()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            Assert.AreEqual(10.123456, qs.Value("double", x => Convert.ToDouble(x!)));

            Assert.AreEqual("SEARCH TERM", qs.Value("search", x => x!.ToUpperInvariant()));
        }

        /// <summary>
        /// Test adding and replacing new values
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_AddingAndReplacing()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            qs.Add("newkey", "new value");

            qs.Replace("search", "new search term");

            qs.AddOrReplace("page", 10);

            Assert.AreEqual("new value", qs.Value("newkey"));

            var searchValue = qs.Value("search");

            Assert.AreEqual("new search term", searchValue);

            Assert.AreEqual(10, qs.Value<int>("page"));

            object obj = new string("camembert");

            qs.Add("cheese", obj);

            Assert.AreEqual("camembert", qs.Value("cheese"));
        }

        /// <summary>
        /// Test removing values
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_Removing()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            qs.Remove("search");

            qs.Remove("location");

            qs.Remove("nonexistant");

            qs.Remove("page");

            Assert.AreNotEqual("search term", qs.Value("search"));

            Assert.AreEqual([], qs.Values("location"));

            Assert.IsEmpty(qs.Values("location"));

            Assert.AreNotEqual(1, qs.Value<int>("page"));
        }

        /// <summary>
        /// Test comverting back to a string
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_ToString()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            var expected = "?search=search%20term&page=1&location=london&location=liverpool&location=new%20york&category=category%20one&double=10.123456&debug=True";

            Assert.AreEqual(expected, qs.ToString());
        }

        /// <summary>
        /// Test converting back to a string and stripping empty values out
        /// </summary>
        [TestMethod()]
        public void QueryStringHelper_EmptyValuesToString()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            qs.AddOrReplace("location", string.Empty);

            var expected = "?search=search%20term&page=1&category=category%20one&double=10.123456&debug=True";

            Assert.AreEqual(expected, qs.ToString(removeEmpty: true));
        }

        [TestMethod]
        public void Ctor_FromIQueryCollection_PopulatesDictionary()
        {
            var queryCollection = new QueryCollection(queryStringCollection);
            var qs = new QueryStringHelper(queryCollection);

            Assert.AreEqual("search term", qs.Value("search"));
            CollectionAssert.AreEqual(testLocations, qs.Values("location").ToList());
        }

        [TestMethod]
        public void Ctor_FromHttpRequest_PopulatesDictionary()
        {
            var context = new DefaultHttpContext();
            context.Request.QueryString = QueryString.Create(queryStringCollection);
            var qs = new QueryStringHelper(context.Request);

            Assert.AreEqual("search term", qs.Value("search"));
            Assert.AreEqual(1, qs.Value<int>("page"));
        }

        [TestMethod]
        public void Ctor_FromNameValueCollection_PopulatesDictionary()
        {
            var nvc = new NameValueCollection
            {
                { "search", "search term" },
                { "page", "1" }
            };

            var qs = new QueryStringHelper(nvc);

            Assert.AreEqual("search term", qs.Value("search"));
            Assert.AreEqual(1, qs.Value<int>("page"));
        }

        [TestMethod]
        public void Exists_And_HasValue_Behaviour()
        {
            var qs = new QueryStringHelper(new Dictionary<string, StringValues>
            {
                { "hasValue", "x" },
                { "empty", "" },
                { "multi", new StringValues(["", "x"]) }
            });

            Assert.IsTrue(qs.Exists("hasValue"));
            Assert.IsTrue(qs.HasValue("hasValue"));

            Assert.IsTrue(qs.Exists("empty"));
            Assert.IsFalse(qs.HasValue("empty"));

            Assert.IsTrue(qs.Exists("multi"));
            Assert.IsTrue(qs.HasValue("multi"));

            Assert.IsFalse(qs.Exists("missing"));
            Assert.IsFalse(qs.HasValue("missing"));
        }

        [TestMethod]
        public void RemoveEmptyValues_RemovesOnlyEmpty()
        {
            var dict = new Dictionary<string, StringValues>
            {
                { "search", "search term" },
                { "empty1", StringValues.Empty },
                { "empty2", "" },
                { "nonEmpty", new StringValues(["", "x"]) }
            };
            var qs = new QueryStringHelper(dict);

            qs.RemoveEmptyValues();

            Assert.IsFalse(qs.Exists("empty1"));
            Assert.IsFalse(qs.Exists("empty2"));
            Assert.IsTrue(qs.Exists("search"));
            Assert.IsTrue(qs.Exists("nonEmpty"));
        }

        [TestMethod]
        public void Value_InvalidFormats_ReturnDefault()
        {
            var dict = new Dictionary<string, StringValues>
            {
                { "notInt", "abc" },
                { "notBool", "yes" },
                { "notDouble", "10,33x" } // now truly invalid for any culture
            };
            var qs = new QueryStringHelper(dict);

            Assert.AreEqual(0, qs.Value<int>("notInt"));
            Assert.AreEqual(999, qs.Value<int>("notInt", 999));

            Assert.IsFalse(qs.Value<bool>("notBool"));
            Assert.IsTrue(qs.Value<bool>("notBool", true));

            Assert.AreEqual(0.0, qs.Value<double>("notDouble"));
            Assert.AreEqual(1.5, qs.Value<double>("notDouble", 1.5, CultureInfo.InvariantCulture));
        }

        [TestMethod]
        public void Value_RespectsFormatProviderForDoubles()
        {
            var dict = new Dictionary<string, StringValues>
            {
                { "num", "10,33" }
            };
            var qs = new QueryStringHelper(dict);

            // Default (InvariantCulture) parses as 1033
            Assert.AreEqual(1033.0, qs.Value<double>("num"));

            // German culture parses as 10.33 (comma = decimal)
            var de = new CultureInfo("de-DE");
            Assert.AreEqual(10.33, qs.Value<double>("num", default, de), 0.0001);
        }

        [TestMethod]
        public void Value_UsesFormatProvider()
        {
            var german = new CultureInfo("de-DE");
            var dict = new Dictionary<string, StringValues>
            {
                { "num", "10,5" } // comma as decimal
            };
            var qs = new QueryStringHelper(dict);

            // Without provider, using Convert.ChangeType, may or may not parse
            var defaultParsed = qs.Value<double>("num");
            // With explicit culture, we expect correct parse
            var cultureParsed = qs.Value<double>("num", default, german);

            Assert.AreEqual(10.5, cultureParsed);
        }

        [TestMethod]
        public void NullableValue_RespectsDefault_And_FormatProvider()
        {
            var dict = new Dictionary<string, StringValues>
            {
                { "valid", "123" },
                { "invalid", "abc" }
            };
            var qs = new QueryStringHelper(dict);

            int? v1 = qs.NullableValue<int>("valid");
            int? v2 = qs.NullableValue<int>("invalid", 42);
            int? v3 = qs.NullableValue<int>("missing", 99);

            Assert.AreEqual(123, v1);
            Assert.AreEqual(42, v2);
            Assert.AreEqual(99, v3);
        }

        [TestMethod]
        public void Values_TypedConversion_Works_WithDefaults()
        {
            var dict = new Dictionary<string, StringValues>
            {
                { "ids", new StringValues(["1", "2", "abc", ""]) }
            };
            var qs = new QueryStringHelper(dict);

            var result = qs.Values<int>("ids", defaultValue: -1).ToList();

            CollectionAssert.AreEqual(new[] { 1, 2, -1 }, result);
        }

        [TestMethod]
        public void Add_AppendsValues_WhenKeyExists()
        {
            var dict = new Dictionary<string, StringValues>
            {
                { "key", new StringValues(["a", "b"]) }
            };
            var qs = new QueryStringHelper(dict);

            qs.Add("key", new StringValues(["c", "d"]));

            var values = qs.Values("key", removeEmpty: false).ToArray();
            CollectionAssert.AreEqual(new[] { "a", "b", "c", "d" }, values);
        }

        [TestMethod]
        public void AddOrReplace_Adds_WhenKeyMissing()
        {
            var qs = new QueryStringHelper(new Dictionary<string, StringValues>());

            qs.AddOrReplace("page", 5);

            Assert.AreEqual(5, qs.Value<int>("page"));
        }

        [TestMethod]
        public void Replace_ReturnsFalse_WhenKeyMissing()
        {
            var qs = new QueryStringHelper(new Dictionary<string, StringValues>());

            var replaced = qs.Replace("missing", "value");

            Assert.IsFalse(replaced);
            Assert.IsNull(qs.Value("missing"));
        }

        [TestMethod]
        public void AddMany_WithNullCollection_DoesNotThrow()
        {
            var qs = new QueryStringHelper(new Dictionary<string, StringValues>());

            qs.AddMany<int>("ids", null!);

            Assert.IsFalse(qs.Exists("ids"));
        }

        [TestMethod]
        public void ToQueryString_DoesNotMutateOriginalDictionary()
        {
            var dict = new Dictionary<string, StringValues>
            {
                { "search", "term" },
                { "empty", "" }
            };

            var copy = new Dictionary<string, StringValues>(dict);

            QueryStringHelper.ToQueryString(dict, removeEmpty: true, keysToRemove: ["search"]);

            // original should still contain both keys
            CollectionAssert.AreEquivalent(copy.Keys.ToList(), dict.Keys.ToList());
        }

        [TestMethod]
        public void ToQueryString_RemovesKeysInKeysToRemove()
        {
            var dict = new Dictionary<string, StringValues>
            {
                { "keep", "1" },
                { "remove1", "x" },
                { "remove2", "y" }
            };

            var qs = QueryStringHelper.ToQueryString(dict, removeEmpty: false, keysToRemove: ["remove1", "remove2"]);

            Assert.AreEqual("?keep=1", qs);
        }

        [TestMethod]
        public void ToStringWithoutQuestionMark_StripsLeadingQuestion()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            var s = qs.ToStringWithoutQuestionMark();

            Assert.DoesNotStartWith("?", s);
            Assert.StartsWith("?", qs.ToString());
        }

        [TestMethod]
        public void JobSearchCriteria_CreateFromRequest_MapsAllFields()
        {
            var dict = new Dictionary<string, StringValues>
            {
                { JobSearchCriteria.QsSearchTerm, "nurse" },
                { JobSearchCriteria.QsTeam, new StringValues(["ICU", "Emergency"]) },
                { JobSearchCriteria.QsPage, "2" },
                { JobSearchCriteria.QsPageSize, "50" },
                { JobSearchCriteria.QsLat, "51.5" },
                { JobSearchCriteria.QsLng, "-0.13" },
                { JobSearchCriteria.QsRadius, "25" },
                { JobSearchCriteria.QsCreatedWithin, "7" },
                { JobSearchCriteria.QsRemote, "true" }
            };

            var criteria = JobSearchCriteria.CreateFromRequest(dict);

            Assert.AreEqual("nurse", criteria.SearchTerm);
            CollectionAssert.AreEquivalent(new[] { "ICU", "Emergency" }, criteria.Team.ToList());
            Assert.AreEqual(2, criteria.CurrentPage);
            Assert.AreEqual(50, criteria.PageSize);
            Assert.AreEqual(25, criteria.Radius);
            Assert.AreEqual(TimeSpan.FromDays(7), criteria.CreatedWithin);
            Assert.IsTrue(criteria.Remote);
            Assert.IsTrue(criteria.HasLatitudeLongitude);
            Assert.AreEqual(51.5, criteria.LatitudeLongitude!.Latitude, 1e-6);
        }

        [TestMethod]
        public void JobSearchCriteria_CreateFromRequest_ClampsPageAndPageSize()
        {
            var dict = new Dictionary<string, StringValues>
            {
                { JobSearchCriteria.QsPage, "0" },
                { JobSearchCriteria.QsPageSize, "1000" }
            };

            var criteria = JobSearchCriteria.CreateFromRequest(dict);

            Assert.AreEqual(1, criteria.CurrentPage);
            Assert.AreEqual(50, criteria.PageSize);
        }

        [TestMethod]
        public void Value_ThrowsOnNullName()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            Assert.Throws<ArgumentNullException>(() => qs.Value(null!));
        }

        [TestMethod]
        public void Value_WithConverter_ThrowsWhenConverterIsNull()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            Assert.Throws<ArgumentNullException>(() => qs.Value("search", (Func<string?, int>)null!));
        }

        [TestMethod]
        public void Values_WithConverter_ThrowsWhenConverterIsNull()
        {
            var qs = new QueryStringHelper(queryStringCollection);

            Assert.Throws<ArgumentNullException>(() => qs.Values("search", (Func<string?, int>)null!));
        }

    }
}
