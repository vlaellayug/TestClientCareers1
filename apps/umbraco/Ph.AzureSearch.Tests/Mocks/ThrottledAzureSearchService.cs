using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Azure.Search;
using Ph.Azure.Search.Services;
using Ph.Jobs.Contracts;
using Umbraco.Cms.Core.Cache;

namespace Ph.AzureSearch.Tests.Mocks
{
    /// <summary>
    /// Simulates a search service that fails every other request to test resiliency and retry logic in the consuming code.
    /// </summary>
    public class ThrottledAzureSearchService : MockSearchServiceBase
    {
        private int _totalRequests = 0;

        public ThrottledAzureSearchService(IOptions<AzureSearchConfig> azureConfigOptions, ISearchClientFactory searchClientFactory, AzureSearchRestService restService,
            ILogger<AzureSearchService> logger, AppCaches appCaches, AzureSearchResilienceService resilience)
            : base(azureConfigOptions, searchClientFactory, restService, logger, appCaches, resilience)
        {
            // Inject the dynamic mock client into the base service
            this.searchClient = BuildDynamicMock().Object;
        }

        private Mock<SearchClient> BuildDynamicMock()
        {
            var mock = new Mock<SearchClient>(new Uri("https://localhost"), "mock-index", new AzureKeyCredential("mock-key"));

            mock.Setup(x => x.SearchAsync<AzureJobResult>(
                It.IsAny<string>(),
                It.IsAny<SearchOptions>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns((string term, SearchOptions options, CancellationToken ct) =>
            {
                // 1. Logic check
                int requestNum = Interlocked.Increment(ref _totalRequests);

                if (requestNum % 2 == 0)
                {
                    throw new RequestFailedException(503, "Simulated Service Failure");
                }

                // 2. Build the result synchronously
                var responseMock = new Mock<Response>();
                responseMock.SetupGet(r => r.Status).Returns(200);

                // Get the mock data from your base method
                var mockJobs = GetMockJobSearchResults(maxSearchResults);

                var searchResults = SearchModelFactory.SearchResults(
                    mockJobs,
                    maxSearchResults,
                    null,
                    100d,
                    responseMock.Object);

                // 3. Wrap in Task.FromResult to satisfy the Task return type without an async state machine
                return Task.FromResult(Response.FromValue(searchResults, responseMock.Object));
            });

            return mock;
        }
    }
}
