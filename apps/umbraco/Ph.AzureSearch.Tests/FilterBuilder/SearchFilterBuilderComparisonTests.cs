namespace Ph.AzureSearch.Tests.FilterBuilder
{
    /// <summary>
    /// Search filter builder tests focused on verifying that different methods for appending list-based filters (e.g., AppendList vs. AppendArrayList) produce the expected OData filter strings, and that boolean and date range filters are correctly formatted.
    /// Also includes tests for edge cases such as empty lists, null values, and special characters in string values.
    /// </summary>
    [TestClass]
    public class SearchFilterBuilderComparisonTests : SearchFilterBuilderTestBase
    {
        [TestMethod]
        public void AppendList_DefaultOr_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendList("Team", TestTeams);
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(Team eq 'Marketing' or Team eq 'Information Technology' or Team eq 'Cheese Masters')",
                result);
        }

        [TestMethod]
        public void AppendList_WithAnd_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendList("Team", TestTeams, filterOperator: "and");
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(Team eq 'Marketing' and Team eq 'Information Technology' and Team eq 'Cheese Masters')",
                result);
        }

        [TestMethod]
        public void AppendArrayList_DefaultAny_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendArrayList("Team", TestTeams);
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(Team/any(x: x eq 'Marketing' or x eq 'Information Technology' or x eq 'Cheese Masters'))",
                result);
        }

        [TestMethod]
        public void AppendArrayList_WithAll_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendArrayList("Team", TestTeams, matchOperator: "all");
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(Team/all(x: x eq 'Marketing' or x eq 'Information Technology' or x eq 'Cheese Masters'))",
                result);
        }

        [TestMethod]
        public void AppendArrayList_WithAnd_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendArrayList("Team", TestTeams, filterOperator: "and");
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(Team/any(x: x eq 'Marketing' and x eq 'Information Technology' and x eq 'Cheese Masters'))",
                result);
        }

        [TestMethod]
        public void AppendBoolean_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendBoolean("Remote", true);
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(Remote eq true)", result);
        }

        [TestMethod]
        public void AppendBoolean_Null_DoesNotAppend()
        {
            this.FilterBuilder.AppendBoolean("Remote", null);
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(string.Empty, result);
        }

        [TestMethod]
        public void AppendDateRange_BuildsExpectedFilter()
        {
            var date = new DateTimeOffset(2023, 1, 1, 0, 0, 0, TimeSpan.Zero);

            this.FilterBuilder.AppendDateRange("CreatedDate", date, "gt");
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(CreatedDate gt 2023-01-01T00:00:00.0000000+00:00)", result);
        }

        [TestMethod]
        public void AppendSearchIn_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendSearchIn("Team", TestTeams);
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "search.in(Team, 'Marketing,Information Technology,Cheese Masters', ',')",
                result);
        }

        [TestMethod]
        public void AppendSearchIn_WithWhitespaceAndDuplicates_TrimsAndDeduplicates()
        {
            this.FilterBuilder.AppendSearchIn("Team", [" Marketing ", "Marketing", "Sales"]);
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "search.in(Team, 'Marketing,Sales', ',')",
                result);
        }

        [TestMethod]
        public void AppendFilter_WithWhitespaceValue_IgnoresClauseByDefault()
        {
            this.FilterBuilder.AppendFilter("Team", "   ");
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(string.Empty, result);
        }

        [TestMethod]
        public void AppendFilter_WithWhitespaceValue_AppendsWhenIgnoreIfEmptyIsFalse()
        {
            this.FilterBuilder.AppendFilter("Team", "   ", ignoreIfEmpty: false);
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(Team eq '   ')", result);
        }

        [TestMethod]
        public void AppendFilter_EscapesSingleQuotes()
        {
            this.FilterBuilder.AppendFilter("Team", "Engineer's Guild");
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(Team eq 'Engineer''s Guild')", result);
        }

        [TestMethod]
        public void AppendList_WithIntegers_DoesNotQuoteValues()
        {
            this.FilterBuilder.AppendList("Rating", new[] { 1, 2, 3 });
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(Rating eq 1 or Rating eq 2 or Rating eq 3)", result);
        }

        [TestMethod]
        public void AppendList_WithBooleans_DoesNotQuoteValues()
        {
            this.FilterBuilder.AppendList("IsOpen", new[] { true, false });
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(IsOpen eq true or IsOpen eq false)", result);
        }

        [TestMethod]
        public void AppendList_Empty_DoesNotAppend()
        {
            this.FilterBuilder.AppendList("Empty", Enumerable.Empty<string>());
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(string.Empty, result);
        }
    }
}
