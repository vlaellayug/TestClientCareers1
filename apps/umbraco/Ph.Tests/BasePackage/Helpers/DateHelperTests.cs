using Ph.BasePackage.Helpers;
using System.Globalization;

namespace Ph.Tests.BasePackage.Helpers
{
    [TestClass]
    public class DateHelperTests
    {
        [TestMethod]
        // Same month/year, day-first ordering (en-GB)
        [DataRow("1-15 January 2020", "2020-01-01", "2020-01-15", "en-GB")]
        // Only a start date provided (no end date)
        [DataRow("1 January 2020", "2020-01-01", "", "en-GB")]
        // Different months, same year
        [DataRow("15 January - 15 February 2020", "2020-01-15", "2020-02-15", "en-GB")]
        // Different years
        [DataRow("31 December 2020 - 1 January 2021", "2020-12-31", "2021-01-01", "en-GB")]
        // Year-first ordering (sv-SE culture typically uses a yyyy-first short date pattern)
        [DataRow("2020 januari 1-15", "2020-01-01", "2020-01-15", "sv-SE")]
        // Same day for start and end
        [DataRow("1-1 January 2020", "2020-01-01", "2020-01-01", "en-GB")]
        public void FormatDateRangeTests(string expected, string startDateStr, string endDateStr, string cultureCode)
        {
            DateTime startDate = DateTime.Parse(startDateStr, CultureInfo.InvariantCulture);
            DateTime? endDate = string.IsNullOrWhiteSpace(endDateStr)
                ? (DateTime?)null
                : DateTime.Parse(endDateStr, CultureInfo.InvariantCulture);

            var result = DateHelper.FormatDateRange(startDate, endDate, cultureCode);
            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        // Only a start date provided.
        [DataRow("January 1, 2020", "2020-01-01", "", "en-US")]
        // Same month and year.
        [DataRow("January 1-15, 2020", "2020-01-01", "2020-01-15", "en-US")]
        // Different months but same year.
        [DataRow("January 15 - February 15, 2020", "2020-01-15", "2020-02-15", "en-US")]
        // Different years.
        [DataRow("December 31, 2020 - January 1, 2021", "2020-12-31", "2021-01-01", "en-US")]
        // Same day for start and end.
        [DataRow("January 1-1, 2020", "2020-01-01", "2020-01-01", "en-US")]
        public void FormatDateRange_enUS_Tests(string expected, string startDateStr, string endDateStr, string cultureCode)
        {
            DateTime startDate = DateTime.Parse(startDateStr, CultureInfo.InvariantCulture);
            DateTime? endDate = string.IsNullOrWhiteSpace(endDateStr)
                ? (DateTime?)null
                : DateTime.Parse(endDateStr, CultureInfo.InvariantCulture);

            var result = DateHelper.FormatDateRange(startDate, endDate, cultureCode);
            Assert.AreEqual(expected, result);
        }
    }

}