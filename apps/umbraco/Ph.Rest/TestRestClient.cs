using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ph.Rest
{
    public class TestRestClient : RestClientBase
    {
        public TestRestClient(HttpClient httpClient, ILogger<TestRestClient> logger, IOptions<TestRestConfig> configOptions, EmptyTokenService tokenService)
            : base(httpClient, logger, configOptions, tokenService)
        {
        }
    }

    public class TestRestConfig : IRestConfig
    {
        public string ServiceName { get; init; } = "Rest Test";

        // Default to httpbin.org for testing, but can be overridden in tests to point to our in-memory server
        public Uri ApiBaseUri { get; init; } = new("https://httpbin.org/");
    }
}
