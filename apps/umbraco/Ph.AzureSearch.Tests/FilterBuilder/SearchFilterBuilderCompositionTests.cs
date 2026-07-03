namespace Ph.AzureSearch.Tests.FilterBuilder
{
    /// <summary>
    /// Search filter builder tests focused on composition of multiple clauses, including raw fragments, and ensuring correct operator precedence and grouping in the resulting filter string.
    /// </summary>
    [TestClass]
    public class SearchFilterBuilderCompositionTests : SearchFilterBuilderTestBase
    {
        [TestMethod]
        public void AppendRaw_AppendsRawFragment()
        {
            this.FilterBuilder.AppendRaw("Status eq 'Active'");
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("Status eq 'Active'", result);
        }

        [TestMethod]
        public void FluentMethodChaining_BuildsExpectedFilter()
        {
            this.FilterBuilder
                .AppendList("Team", TestTeams)
                .And()
                .AppendBoolean("Remote", true)
                .Or()
                .AppendList("Location", TestLocations);

            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(Team eq 'Marketing' or Team eq 'Information Technology' or Team eq 'Cheese Masters') and (Remote eq true) or (Location eq 'Liverpool' or Location eq 'London' or Location eq 'New York')",
                result);
        }

        [TestMethod]
        public void AppendDefault_MultipleMixedClauses_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendArrayList("Team", TestTeams);
            this.FilterBuilder.AppendBoolean("Remote", false);
            this.FilterBuilder.AppendList("Empty", Enumerable.Empty<string>());
            this.FilterBuilder.AppendList("Location", TestLocations);

            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(Team/any(x: x eq 'Marketing' or x eq 'Information Technology' or x eq 'Cheese Masters')) and (Remote eq false) and (Location eq 'Liverpool' or Location eq 'London' or Location eq 'New York')",
                result);
        }

        [TestMethod]
        public void AppendComplexMixedQuery_WithAppendRaw_BuildsExpectedFilter()
        {
            this.FilterBuilder.AppendFilter("WorkType", "Hybrid", filterOperator: "eq")
                .Or()
                .AppendList("Team", TestTeams)
                .And()
                .AppendArrayList("Location", TestLocations)
                .And()
                .AppendRaw("DisplayDate gt 2024-05-25T14:30:00.0000000+00:00");

            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(
                "(WorkType eq 'Hybrid') or (Team eq 'Marketing' or Team eq 'Information Technology' or Team eq 'Cheese Masters') and (Location/any(x: x eq 'Liverpool' or x eq 'London' or x eq 'New York')) and DisplayDate gt 2024-05-25T14:30:00.0000000+00:00",
                result);
        }

        [TestMethod]
        public void AndMultipleTimes_WithoutClauses_RemainsEmpty()
        {
            this.FilterBuilder.And().And().And();
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(string.Empty, result);
        }

        [TestMethod]
        public void EmptyBuilder_ReturnsEmptyString()
        {
            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(string.Empty, result);
        }

        [TestMethod]
        public void Reset_ClearsBuilderState()
        {
            this.FilterBuilder.AppendList("Team", TestTeams);
            this.FilterBuilder.Reset();

            string result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(string.Empty, result);
        }

        [TestMethod]
        public void Or_AppliesOnlyToNextClause_ThenResetsToAnd()
        {
            this.FilterBuilder
                .AppendBoolean("A", true)
                .Or()
                .AppendBoolean("B", true)
                .AppendBoolean("C", true);

            var result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(A eq true) or (B eq true) and (C eq true)", result);
        }

        [TestMethod]
        public void Reset_ClearsPendingJoinOperator()
        {
            this.FilterBuilder
                .AppendBoolean("A", true)
                .Or()
                .Reset()
                .AppendBoolean("B", true);

            var result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(B eq true)", result);
        }

        [TestMethod]
        public void AppendSearchIn_EscapesSingleQuotes()
        {
            this.FilterBuilder.AppendSearchIn("Team", new[] { "Engineer's Guild", "Marketing" });

            var result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("search.in(Team, 'Engineer''s Guild,Marketing', ',')", result);
        }

        [TestMethod]
        public void AppendArrayList_EscapesSingleQuotes()
        {
            this.FilterBuilder.AppendArrayList("Tags", new[] { "Children's", "Women's" });

            var result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(Tags/any(x: x eq 'Children''s' or x eq 'Women''s'))", result);
        }

        [TestMethod]
        public void AppendRaw_Whitespace_DoesNotAppend()
        {
            this.FilterBuilder.AppendRaw("   ");

            var result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual(string.Empty, result);
        }

        [TestMethod]
        public void AppendArrayList_IgnoresWhitespaceItems()
        {
            this.FilterBuilder.AppendArrayList("Tags", new[] { "A", " ", "B" });

            var result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(Tags/any(x: x eq 'A' or x eq 'B'))", result);
        }

        [TestMethod]
        public void AppendFilter_AllowsNestedFieldPath()
        {
            this.FilterBuilder.AppendFilter("Address/City", "London");

            var result = this.FilterBuilder.ToFilterString();

            Assert.AreEqual("(Address/City eq 'London')", result);
        }
    }
}
