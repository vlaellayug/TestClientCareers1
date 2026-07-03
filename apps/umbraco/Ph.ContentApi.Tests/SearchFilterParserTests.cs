using FluentAssertions;
using Ph.ContentApi.Services.Search;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public sealed class SearchFilterParserTests
    {
        private SearchFilterParser parser = null!;

        [TestInitialize]
        public void Setup() => this.parser = new SearchFilterParser();

        [TestMethod]
        public void ParseFilters_ParsesValidContentTypeAndName()
        {
            var result = this.parser.ParseFilters(new[] { "contentType:blogPost", "name:Hello" });

            result.Should().NotBeNull();
            result!.Should().BeEquivalentTo(new[]
            {
                ("contentType", "blogPost"),
                ("name", "Hello")
            });
        }

        [TestMethod]
        public void ParseFilters_SkipsEmptyEntries()
        {
            var result = this.parser.ParseFilters(new[] { "", "contentType:blogPost", "" });

            result.Should().ContainSingle()
                .Which.Should().Be(("contentType", "blogPost"));
        }

        [TestMethod]
        public void ParseFilters_TrimsWhitespaceAroundFieldAndValue()
        {
            var result = this.parser.ParseFilters(new[] { "  contentType : blogPost  " });

            result.Should().ContainSingle()
                .Which.Should().Be(("contentType", "blogPost"));
        }

        [TestMethod]
        public void ParseFilters_FieldNameMatchIsCaseInsensitive()
        {
            var result = this.parser.ParseFilters(new[] { "ContentType:blogPost" });

            result.Should().NotBeNull();
            result!.Should().ContainSingle();
        }

        [TestMethod]
        public void ParseFilters_SkipsEntriesWithEmptyValue()
        {
            var result = this.parser.ParseFilters(new[] { "contentType:" });

            result.Should().NotBeNull();
            result!.Should().BeEmpty();
        }

        [TestMethod]
        public void ParseFilters_ReturnsNullWhenDelimiterMissing()
        {
            var result = this.parser.ParseFilters(new[] { "contentTypeBlogPost" });

            result.Should().BeNull();
        }

        [TestMethod]
        public void ParseFilters_ReturnsNullWhenFieldNotAllowed()
        {
            var result = this.parser.ParseFilters(new[] { "secret:value" });

            result.Should().BeNull();
        }

        [TestMethod]
        public void ParseSorts_ParsesAscendingAndDescending()
        {
            var result = this.parser.ParseSorts(new[] { "name:asc", "createDate:desc" });

            result.Should().NotBeNull();
            result!.Should().BeEquivalentTo(new[]
            {
                ("name", true),
                ("createDate", false)
            });
        }

        [TestMethod]
        public void ParseSorts_ReturnsNullWhenDirectionInvalid()
        {
            var result = this.parser.ParseSorts(new[] { "name:sideways" });

            result.Should().BeNull();
        }

        [TestMethod]
        public void ParseSorts_ReturnsNullWhenFieldNotAllowed()
        {
            var result = this.parser.ParseSorts(new[] { "secret:asc" });

            result.Should().BeNull();
        }

        [TestMethod]
        public void ParseSorts_ReturnsNullWhenDelimiterMissing()
        {
            var result = this.parser.ParseSorts(new[] { "nameAsc" });

            result.Should().BeNull();
        }

        [TestMethod]
        public void ParseSorts_DirectionIsCaseInsensitive()
        {
            var result = this.parser.ParseSorts(new[] { "name:ASC" });

            result.Should().NotBeNull();
            result!.Single().ascending.Should().BeTrue();
        }

        [TestMethod]
        public void ParseFetch_ReturnsNullForNullOrWhitespace()
        {
            this.parser.ParseFetch(null).Should().BeNull();
            this.parser.ParseFetch("").Should().BeNull();
            this.parser.ParseFetch("   ").Should().BeNull();
        }

        [TestMethod]
        [DataRow("ancestors:id", "ancestors", "id")]
        [DataRow("children:path", "children", "path")]
        [DataRow("descendants:id", "descendants", "id")]
        [DataRow("ANCESTORS:ID", "ancestors", "id")]
        public void ParseFetch_ParsesAllowedTypesAndLowercases(string input, string expectedType, string expectedProperty)
        {
            var result = this.parser.ParseFetch(input);

            result.Should().NotBeNull();
            result!.Value.type.Should().Be(expectedType);
            result.Value.property.Should().Be(expectedProperty);
        }

        [TestMethod]
        public void ParseFetch_ReturnsNullForUnknownType()
        {
            this.parser.ParseFetch("siblings:id").Should().BeNull();
        }

        [TestMethod]
        public void ParseFetch_ReturnsNullForBadShape()
        {
            this.parser.ParseFetch("ancestors").Should().BeNull();
            this.parser.ParseFetch("ancestors:id:extra").Should().BeNull();
        }

        [TestMethod]
        public void AllowedSets_ContainDocumentedConstants()
        {
            this.parser.AllowedFilterFields.Should().BeEquivalentTo(new[]
            {
                SearchConstants.FilterFields.ContentType,
                SearchConstants.FilterFields.Name
            });

            this.parser.AllowedSortFields.Should().BeEquivalentTo(new[]
            {
                SearchConstants.SortFields.Name,
                SearchConstants.SortFields.CreateDate,
                SearchConstants.SortFields.UpdateDate
            });

            this.parser.AllowedFetchValues.Should().BeEquivalentTo(new[]
            {
                SearchConstants.FetchTypes.Ancestors,
                SearchConstants.FetchTypes.Children,
                SearchConstants.FetchTypes.Descendants
            });
        }
    }
}
