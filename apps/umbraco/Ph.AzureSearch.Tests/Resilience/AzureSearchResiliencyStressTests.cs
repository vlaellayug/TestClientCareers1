using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Azure.Search;
using Ph.Azure.Search.Services;
using Ph.AzureSearch.Tests.Mocks;
using Ph.Jobs.Contracts;
using Ph.Rest;
using Umbraco.Cms.Core.Cache;

namespace Ph.AzureSearch.Tests.Resilience
{
    /// <summary>
    /// Used to stress test the AzureSearchResilienceService by hammering the ThrottledAzureSearchService with multiple concurrent calls.
    /// </summary>
    [TestClass]
    public class AzureSearchResiliencyStressTests
    {
        private SearchStateService _state = null!;
        private ThrottledAzureSearchService _service = null!;

        [TestInitialize]
        public void Setup()
        {
            var loggerState = new Mock<ILogger<SearchStateService>>();
            var loggerService = new Mock<ILogger<AzureSearchService>>();
            var loggerResilience = new Mock<ILogger<AzureSearchResilienceService>>();
            var loggerRest = new Mock<ILogger<AzureSearchRestService>>();

            _state = new SearchStateService(loggerState.Object);
            var resilience = new AzureSearchResilienceService(_state, loggerResilience.Object);

            // 1. Create a Fake HttpMessageHandler to avoid actual network calls
            var handlerMock = new Mock<HttpMessageHandler>();
            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("https://localhost")
            };

            // 2. Setup dependencies
            var config = Options.Create(new AzureSearchConfig
            {
                IndexName = "test",
                ServiceName = "MockService"
            });

            // 3. Create a REAL instance of the sealed service
            // We pass the fake httpClient so it never makes real web calls
            var realRestService = new AzureSearchRestService(
                httpClient,
                loggerRest.Object,
                config,
                new EmptyTokenService());

            // 4. Initialize your Throttled Mock
            _service = new ThrottledAzureSearchService(
                config,
                new Mock<ISearchClientFactory>().Object,
                realRestService,
                loggerService.Object,
                AppCaches.NoCache,
                resilience
            );
        }

        [TestMethod]
        public async Task HammerService_VerifyNoHangs()
        {
            int totalCalls = 20;
            int successCount = 0;

            await Parallel.ForAsync(0, totalCalls, new ParallelOptions { MaxDegreeOfParallelism = 5 }, async (i, ct) =>
            {
                try
                {
                    var result = await _service.SearchAsync<AzureJobResult>("test", ct: ct);

                    // Avoid .CountAsync() which can hang on mocks
                    // Just iterate the first page to prove it works
                    int count = 0;
                    await foreach (var item in result.GetResultsAsync().WithCancellation(ct))
                    {
                        count++;
                    }
                    if (count > 0) Interlocked.Increment(ref successCount);
                }
                catch { /* Expected failures/blocks */ }
            });

            Assert.IsGreaterThan(0, successCount);
        }
    }
}
