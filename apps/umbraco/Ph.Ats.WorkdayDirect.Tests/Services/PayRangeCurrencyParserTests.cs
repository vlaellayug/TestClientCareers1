using Ph.Ats.WorkdayDirect.Services;

namespace Ph.Ats.WorkdayDirect.Tests.Services
{
    [TestClass]
    public sealed class PayRangeCurrencyParserTests
    {
        // Each row: input, expected min, expected max, expected currency symbol.
        // Covers the format variations supplied by the client (different thousands separators, currency symbols).
        [TestMethod]
        [DataRow("€35,828 - €66,537 per year", 35828d, 66537d, "€")]
        [DataRow("$148,603 - $275,977 per year", 148603d, 275977d, "$")]
        [DataRow("zł207,689 - zł385,708 per year", 207689d, 385708d, "zł")]
        [DataRow("€32,423 - €60,214 per year", 32423d, 60214d, "€")]
        [DataRow("₱359,238 - ₱667,157 per year", 359238d, 667157d, "₱")]
        [DataRow("₪149,612 - ₪277,851 per year", 149612d, 277851d, "₪")]
        [DataRow("$85.771 - $159.290 per year", 85771d, 159290d, "$")]
        [DataRow("₹1.823.461 - ₹3.386.428 per year", 1823461d, 3386428d, "₹")]
        [DataRow("£56.113 - £104.210 per year", 56113d, 104210d, "£")]
        [DataRow("£56 113 - £104 210 per year", 56113d, 104210d, "£")]
        [DataRow("$61 736 - $114 653 per year", 61736d, 114653d, "$")]
        [DataRow("$227 235 - $422 008 per year", 227235d, 422008d, "$")]
        [DataRow("zł136 617 - zł253 718 per year", 136617d, 253718d, "zł")]
        public void TryParse_ParsesAllSupportedFormats(string input, double expectedMin, double expectedMax, string expectedCurrency)
        {
            var ok = PayRangeCurrencyParser.TryParse(input, out var min, out var max, out var currency);

            Assert.IsTrue(ok, $"Expected successful parse for '{input}'");
            Assert.AreEqual(expectedMin, min, $"min for '{input}'");
            Assert.AreEqual(expectedMax, max, $"max for '{input}'");
            Assert.AreEqual(expectedCurrency, currency, $"currency for '{input}'");
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow("Salary commensurate with experience")]
        [DataRow("per year")]
        public void TryParse_ReturnsFalseForUnparseable(string? input)
        {
            var ok = PayRangeCurrencyParser.TryParse(input, out var min, out var max, out var currency);

            Assert.IsFalse(ok);
            Assert.IsNull(min);
            Assert.IsNull(max);
            // currency is allowed to be null OR captured (we don't strictly assert it here for unparseable input)
        }

        [TestMethod]
        public void TryParse_SingleNumber_ReturnsMinOnly()
        {
            // A defensive case - if Workday ever returns just one figure, we should still surface it as Min.
            var ok = PayRangeCurrencyParser.TryParse("€50,000 per year", out var min, out var max, out var currency);

            Assert.IsTrue(ok);
            Assert.AreEqual(50000d, min);
            Assert.IsNull(max);
            Assert.AreEqual("€", currency);
        }
    }
}
