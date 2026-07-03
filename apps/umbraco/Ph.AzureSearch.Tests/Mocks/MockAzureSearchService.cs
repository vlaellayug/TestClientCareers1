using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Search;
using Ph.Azure.Search.Services;
using Umbraco.Cms.Core.Cache;

namespace Ph.AzureSearch.Tests.Mocks
{
    /// <summary>
    /// Mock search service that returns "fake" job results
    /// </summary>
    public class MockAzureSearchService : MockSearchServiceBase
    {
        public MockAzureSearchService(IOptions<AzureSearchConfig> azureConfigOptions, ISearchClientFactory searchClientFactory, AzureSearchRestService restService, ILogger<AzureSearchService> logger, AppCaches appCaches, AzureSearchResilienceService resilience)
            : base(azureConfigOptions, searchClientFactory, restService, logger, appCaches, resilience)
        {
        }
    }
}
