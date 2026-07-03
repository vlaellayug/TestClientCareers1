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
    /// Base class for a mock search client
    /// </summary>
    public abstract class MockSearchServiceBase : AzureSearchService
    {
        protected double? minReturnedCoverage = null;

        protected int maxSearchResults = 20;

        public MockSearchServiceBase(IOptions<AzureSearchConfig> azureConfigOptions, ISearchClientFactory searchClientFactory, AzureSearchRestService restService, ILogger<AzureSearchService> logger, AppCaches appCaches, AzureSearchResilienceService resilience)
            : base(azureConfigOptions, searchClientFactory, restService, logger, appCaches, resilience)
        {
            var responseMock = GetMockResponse();
            var clientMock = GetMockSearchClient(responseMock);
            this.searchClient = clientMock.Object;
        }

        protected override bool ValidateDocumentKey => false;

        protected static Mock<Response> GetMockResponse()
        {
            return new Mock<Response>();
        }

        protected Mock<SearchClient> GetMockSearchClient(Mock<Response> responseMock)
        {
            var clientMock = new Mock<SearchClient>(() => new SearchClient(new Uri("https://localhost"), "index", new AzureKeyCredential("key")));
            clientMock.SetupGet(x => x.IndexName).Returns("index");
            clientMock.Setup(x => x.SearchAsync<AzureJobResult>(
                    It.IsAny<string>(),
                    It.IsAny<SearchOptions>(),
                    It.IsAny<CancellationToken>()
                ))
                .Returns(
                    Task.FromResult(
                        Response.FromValue(
                            SearchModelFactory.SearchResults(GetMockJobSearchResults(maxSearchResults),
                                maxSearchResults,
                                null,
                                minReturnedCoverage,
                                responseMock.Object),
                            responseMock.Object)));

            clientMock.Setup(x => x.GetDocumentAsync<AzureJobWithRelated>(It.IsAny<string>(), null, default)).Returns(
                    Task.FromResult(
                        Response.FromValue(GetJobResultWithRelated(1), responseMock.Object)));

            return clientMock;
        }

        protected static List<SearchResult<AzureJobResult>> GetMockJobSearchResults(int amount)
        {
            List<SearchResult<AzureJobResult>> results = new(amount);

            for (int i = 0; i < amount; i++)
            {
                AzureJobResult result = GetJobResult(i);

                results.Add(SearchModelFactory.SearchResult(result, 0.9, null));
            }

            return results;
        }

        protected static AzureJobResult GetJobResult(int i)
        {
            string id = "r-000" + i;
            string title = $"Mock Job Result {i}";

            var result = new AzureJobResult()
            {
                Id = id,
                Reference = "R-000" + i,
                Title = title,
                DisplayDate = DateTime.Today.AddDays(Random.Shared.Next(-50, 0)),
                Teams = [new AzureJobTeam() { Name = "Mock Team", SubTeam = "Mock Sub Team" }],
                ContractType = "Full Time",
                UpdateDate = DateTime.Today,
                Locations = [new AzureJobLocation() { Identifier = "Somewhere, UK", City = "Somewhere", Region = "Someplace", Country = "United Kingdom" }],
                Urls =
                [
                    new AzureJobUrl()
                        {
                            Culture = "en-US",
                            IsDefault = true,
                            Url = CreateUrl(id, title)
                        }
                ]
            };
            return result;
        }

        protected static AzureJobWithRelated GetJobResultWithRelated(int i)
        {
            string id = "r-000" + i;
            string title = $"Mock Job Result {i}";

            var result = new AzureJobWithRelated()
            {
                Id = id,
                Reference = "R-000" + i,
                Title = title,
                DisplayDate = DateTime.Today.AddDays(Random.Shared.Next(-50, 0)),
                Teams = [new AzureJobTeam() { Name = "Mock Team", SubTeam = "Mock Sub Team" }],
                ContractType = "Full Time",
                UpdateDate = DateTime.Today,
                Description = "<p>This is a mock job that is just used for testing.<p><p>This is a mock job that is just used for testing.<p><p>This is a mock job that is just used for testing.<p>",
                InternalName = id,
                WorkPattern = "On-Site",
                Locations = [new AzureJobLocation() { Identifier = "Somewhere, UK", City = "Somewhere", Region = "Someplace", Country = "United Kingdom" }],
                Urls =
                [
                    new AzureJobUrl()
                        {
                            Culture = "en-US",
                            IsDefault = true,
                            Url = CreateUrl(id, title)
                        }
                ]
            };
            return result;
        }

        private static string CreateUrl(string id, string title)
        {
            return $"/en/jobs/{id}/{Uri.EscapeDataString(title.Replace(" ", "_"))}/";
        }

        protected override void ValidateIndex()
        {
        }
    }
}
