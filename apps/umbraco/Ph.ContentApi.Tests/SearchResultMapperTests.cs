using Examine;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Ph.ContentApi.Services;
using Ph.ContentApi.Services.Search;
using Umbraco.Cms.Web.Common;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public sealed class SearchResultMapperTests
    {
        private Mock<IUmbracoHelperAccessor> umbracoHelperAccessor = null!;
        private Mock<IContentJsonSerializationService> contentJsonSerializationService = null!;
        private Mock<ILogger<SearchResultMapper>> logger = null!;
        private SearchResultMapper mapper = null!;

        [TestInitialize]
        public void Setup()
        {
            this.umbracoHelperAccessor = new Mock<IUmbracoHelperAccessor>();
            this.contentJsonSerializationService = new Mock<IContentJsonSerializationService>();
            this.logger = new Mock<ILogger<SearchResultMapper>>();
            this.mapper = new SearchResultMapper(
                this.umbracoHelperAccessor.Object,
                this.contentJsonSerializationService.Object,
                this.logger.Object);
        }

        [TestMethod]
        public async Task MapToApiContentAsync_ReturnsEmptyWhenNoResults()
        {
            var searchResults = new Mock<ISearchResults>();
            searchResults.SetupGet(x => x.TotalItemCount).Returns(0);

            var result = await this.mapper.MapToApiContentAsync(searchResults.Object, 0, 10);

            result.Total.Should().Be(0);
            result.Items.Should().BeEmpty();
            this.umbracoHelperAccessor.Verify(
                x => x.TryGetUmbracoHelper(out It.Ref<global::Umbraco.Cms.Web.Common.UmbracoHelper?>.IsAny),
                Times.Never);
        }

        [TestMethod]
        public async Task MapToApiContentAsync_ThrowsWhenUmbracoHelperUnavailable()
        {
            var searchResults = BuildSearchResults(totalCount: 1, results: new[]
            {
                BuildResult(Guid.NewGuid().ToString())
            });

            global::Umbraco.Cms.Web.Common.UmbracoHelper? helper = null;
            this.umbracoHelperAccessor
                .Setup(x => x.TryGetUmbracoHelper(out helper))
                .Returns(false);

            var act = async () => await this.mapper.MapToApiContentAsync(searchResults, 0, 10);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("Unable to access Umbraco helper");
        }

        [TestMethod]
        public void ExtractContentIds_ParsesValidGuidsAndDropsMalformed()
        {
            var validGuid = Guid.NewGuid();
            var searchResults = BuildSearchResults(totalCount: 3, results: new[]
            {
                BuildResult(validGuid.ToString()),
                BuildResult("not-a-guid"),
                BuildResultWithoutKey()
            });

            var ids = this.mapper.ExtractContentIds(searchResults).ToArray();

            ids.Should().ContainSingle().Which.Should().Be(validGuid);
            this.logger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [TestMethod]
        public void ExtractContentIds_ReturnsEmptyWhenNoResultsHaveKey()
        {
            var searchResults = BuildSearchResults(totalCount: 1, results: new[]
            {
                BuildResultWithoutKey()
            });

            var ids = this.mapper.ExtractContentIds(searchResults);

            ids.Should().BeEmpty();
        }

        private static ISearchResults BuildSearchResults(long totalCount, ISearchResult[] results)
        {
            var mock = new Mock<ISearchResults>();
            mock.SetupGet(x => x.TotalItemCount).Returns(totalCount);
            mock.Setup(x => x.GetEnumerator()).Returns(() => ((IEnumerable<ISearchResult>)results).GetEnumerator());
            return mock.Object;
        }

        private static ISearchResult BuildResult(string keyValue)
        {
            var mock = new Mock<ISearchResult>();
            var values = new Dictionary<string, string>
            {
                [SearchConstants.IdFieldName] = keyValue
            };
            mock.SetupGet(x => x.Values).Returns(values);
            return mock.Object;
        }

        private static ISearchResult BuildResultWithoutKey()
        {
            var mock = new Mock<ISearchResult>();
            mock.SetupGet(x => x.Values).Returns(new Dictionary<string, string>());
            return mock.Object;
        }
    }
}
