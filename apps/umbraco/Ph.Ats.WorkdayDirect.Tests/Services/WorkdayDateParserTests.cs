using Ph.Ats.WorkdayDirect.Services;

namespace Ph.Ats.WorkdayDirect.Tests.Services
{
    [TestClass]
    public sealed class WorkdayDateParserTests
    {
        [TestMethod]
        // Negative offsets (US): UTC = local + |offset|
        [DataRow("2026-02-17-08:00", 2026, 2, 17, 8, 0)]   // PST midnight -> 08:00 UTC same day
        [DataRow("2026-02-11-08:00", 2026, 2, 11, 8, 0)]
        [DataRow("2026-02-20-08:00", 2026, 2, 20, 8, 0)]
        [DataRow("2025-03-10-07:00", 2025, 3, 10, 7, 0)]   // PDT
        // Positive offset (e.g. India): UTC = local - offset; midnight IST -> 18:30 UTC previous day
        [DataRow("2026-02-17+05:30", 2026, 2, 16, 18, 30)]
        // UTC itself
        [DataRow("2026-02-17+00:00", 2026, 2, 17, 0, 0)]
        [DataRow("2026-02-17-00:00", 2026, 2, 17, 0, 0)]
        public void TryParseUtc_ParsesValidFormats(string input, int year, int month, int day, int hour, int minute)
        {
            var ok = WorkdayDateParser.TryParseUtc(input, out var utc);

            Assert.IsTrue(ok, $"Expected parse to succeed for '{input}'");
            Assert.IsNotNull(utc);
            Assert.AreEqual(new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc), utc.Value);
            Assert.AreEqual(DateTimeKind.Utc, utc.Value.Kind);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow("2026-02-17")]                  // missing offset
        [DataRow("2026-02-17T00:00:00Z")]        // ISO 8601 with time - not the Workday RaaS format
        [DataRow("17/02/2026")]                  // localised
        [DataRow("not a date")]
        [DataRow("2026-13-17-08:00")]            // invalid month
        [DataRow("2026-02-17-25:00")]            // out-of-range offset hours
        public void TryParseUtc_ReturnsFalseForInvalid(string? input)
        {
            var ok = WorkdayDateParser.TryParseUtc(input, out var utc);

            Assert.IsFalse(ok);
            Assert.IsNull(utc);
        }
    }
}
