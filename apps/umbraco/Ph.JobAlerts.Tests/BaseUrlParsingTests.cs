using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Pins the parser used by <see cref="BaseUrlResolver"/> for Umbraco domain strings. Umbraco's back office
    /// stores hostnames in three different forms depending on how the operator typed them — getting any of these
    /// wrong silently breaks the absolute URLs in alert emails.
    /// </summary>
    [TestClass]
    public class BaseUrlParsingTests
    {
        // ---- Empty / junk input ----

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow("#")]              // Umbraco's "no URL" sentinel
        [DataRow("/en")]            // relative path — unusable
        [DataRow("/")]
        public void Parse_UnusableInput_ReturnsNull(string? input)
        {
            Assert.IsNull(BaseUrlParsing.Parse(input));
        }

        [TestMethod]
        [DataRow("ftp://example.com")]      // non-http(s) scheme rejected
        [DataRow("file:///c:/temp")]
        [DataRow("javascript:alert(1)")]    // wouldn't want this in email links anyway
        public void Parse_NonHttpScheme_ReturnsNull(string input)
        {
            Assert.IsNull(BaseUrlParsing.Parse(input));
        }

        // ---- Full URLs ----

        [TestMethod]
        [DataRow("https://www.example.com")]
        [DataRow("http://www.example.com")]
        [DataRow("https://www.example.com/")]
        public void Parse_FullUrl_ReturnsHostOnly(string input)
        {
            var result = BaseUrlParsing.Parse(input);

            Assert.IsNotNull(result);
            // Either http or https — but no trailing path beyond root.
            Assert.AreEqual("www.example.com", result.Host);
            Assert.AreEqual("/", result.AbsolutePath);
        }

        [TestMethod]
        public void Parse_FullUrlWithPath_StripsPath()
        {
            // If an operator typed "https://www.example.com/en" as a domain, the path would leak into every
            // email link unless we strip it. Verify it does.
            var result = BaseUrlParsing.Parse("https://www.example.com/en");

            Assert.IsNotNull(result);
            Assert.AreEqual("www.example.com", result.Host);
            Assert.AreEqual("/", result.AbsolutePath);
        }

        [TestMethod]
        public void Parse_NonDefaultPort_Preserved()
        {
            var result = BaseUrlParsing.Parse("http://localhost:44339");

            Assert.IsNotNull(result);
            Assert.AreEqual("localhost", result.Host);
            Assert.AreEqual(44339, result.Port);
        }

        [TestMethod]
        public void Parse_DefaultPort_NotIncluded()
        {
            var result = BaseUrlParsing.Parse("https://www.example.com:443");

            Assert.IsNotNull(result);
            Assert.AreEqual("https://www.example.com/", result.AbsoluteUri);
        }

        // ---- Bare hosts ----

        [TestMethod]
        [DataRow("www.example.com")]
        [DataRow("happydance.love")]
        [DataRow("sub.domain.example.co.uk")]
        public void Parse_BareHost_AssumesHttps(string input)
        {
            var result = BaseUrlParsing.Parse(input);

            Assert.IsNotNull(result);
            Assert.AreEqual("https", result.Scheme);
            Assert.AreEqual(input, result.Host);
        }

        // ---- Whitespace tolerance ----

        [TestMethod]
        public void Parse_TrimsWhitespace()
        {
            // Operators paste hostnames with stray whitespace surprisingly often.
            var result = BaseUrlParsing.Parse("  https://www.example.com  ");

            Assert.IsNotNull(result);
            Assert.AreEqual("www.example.com", result.Host);
        }

        // ---- FirstUsable: picks the first parseable candidate ----

        [TestMethod]
        public void FirstUsable_ReturnsFirstParseable()
        {
            var result = BaseUrlParsing.FirstUsable(new[] { null, "", "/en", "https://www.example.com", "https://later.example.com" });

            Assert.IsNotNull(result);
            Assert.AreEqual("www.example.com", result.Host);
        }

        [TestMethod]
        public void FirstUsable_AllUnusable_ReturnsNull()
        {
            var result = BaseUrlParsing.FirstUsable(new string?[] { null, "", "/en", "#" });

            Assert.IsNull(result);
        }

        [TestMethod]
        public void FirstUsable_EmptyEnumerable_ReturnsNull()
        {
            Assert.IsNull(BaseUrlParsing.FirstUsable([]));
        }

        // ---- Wildcard pattern (Umbraco wildcard domain) ----

        [TestMethod]
        public void Parse_WildcardOnly_ReturnsNull()
        {
            // A wildcard-only domain entry ("*.example.com") is a routing pattern, not a hostname we can
            // construct an absolute URL from. Should fall through.
            Assert.IsNull(BaseUrlParsing.Parse("*.example.com"));
        }
    }
}
