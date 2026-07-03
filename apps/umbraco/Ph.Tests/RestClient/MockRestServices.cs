using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using Ph.Rest;

namespace Ph.Tests.RestClient
{
    /// <summary>
    /// Used for mocking REST client related services
    /// </summary>
    internal static class MockRestServices
    {
        internal static HttpClient GetMockedHttpClient(HttpResponseMessage responseMessage)
        {
            var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);

            handlerMock
               .Protected()
               // Setup the PROTECTED method SendAsync
               .Setup<Task<HttpResponseMessage>>(
                  "SendAsync",
                  ItExpr.IsAny<HttpRequestMessage>(),
                  ItExpr.IsAny<CancellationToken>()
               )
               .ReturnsAsync(responseMessage)
               .Verifiable();

            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("https://api.example.com/")
            };

            return httpClient;
        }

        internal static Mock<ILogger<RestClientBase>> GetMockedLogger() => new();

        internal static IOptions<TestRestConfig> GetMockedRestConfig()
        {
            var config = new TestRestConfig();
            return Options.Create<TestRestConfig>(config);
        }

        internal static Mock<ITokenService> GetMoqTokentService()
        {
            var mockTokenService = new Mock<ITokenService>();
            return mockTokenService;
        }

        internal static Mock<ITokenService> GetMockedTokenService(bool isValid = true, string token = "mocked-token")
        {
            var tokenServiceMock = new Mock<ITokenService>();

            tokenServiceMock
                .Setup(ts => ts.GetAuthToken(It.IsAny<HttpClient>(), default))
                .ReturnsAsync(new MockAuthToken { IsValid = isValid, Token = token });

            tokenServiceMock
                .Setup(ts => ts.AddTokenToHeader(It.IsAny<HttpRequestHeaders>(), It.IsAny<MockAuthToken>()))
                .Verifiable();

            return tokenServiceMock;
        }

        internal class MockAuthToken : IAccessToken
        {
            public string Token { get; set; } = string.Empty;

            public DateTimeOffset Expires { get; set; }

            public bool IsValid { get; set; }
        }

        internal static MockTestObject GetMockTestObject(int Id = 1, string Name = "Test Item")
        {
            return new MockTestObject()
            {
                Id = Id,
                Name = Name
            };
        }

        internal class MockRestClient : RestClientBase
        {
            public MockRestClient(HttpClient httpClient, ILogger<RestClientBase> logger, IOptions<IRestConfig> configOptions, ITokenService? tokenService = null)
                : base(httpClient, logger, configOptions, tokenService)
            {
            }

            // You can expose protected methods if needed for testing
        }

        internal class MockTestObject
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }

            [JsonPropertyName("name")]
            public string Name { get; set; } = string.Empty;
        }
    }
}
