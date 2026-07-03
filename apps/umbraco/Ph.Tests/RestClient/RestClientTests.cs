using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Moq;
using Moq.Protected;
using Ph.Rest;
using static Ph.Tests.RestClient.MockRestServices;

namespace Ph.Tests.RestClient
{
    /// <summary>
    /// Tests an instance of the <see cref="RestClientBase"/>
    /// </summary>
    [TestClass]
    public class RestClientTests
    {
        private Mock<ILogger<RestClientBase>> loggerMock = null!;
        private IOptions<TestRestConfig> configOptions = null!;
        private Mock<ITokenService> tokenServiceMock = null!;

        public TestContext TestContext { get; set; } = null!;

        [TestInitialize]
        public void Setup()
        {
            this.loggerMock = MockRestServices.GetMockedLogger();
            this.configOptions = MockRestServices.GetMockedRestConfig();
            this.tokenServiceMock = MockRestServices.GetMockedTokenService();
        }

        [TestMethod]
        public async Task Get_ReturnsSuccessResponse()
        {
            // Arrange
            var responseContent = "{\"id\":1,\"name\":\"Test Item\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = MockRestServices.GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get<MockTestObject>("test/path", includeJson: true, cancellationToken: CancellationToken.None, "1");

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
            Assert.IsNotNull(result.Model);
            Assert.AreEqual(1, result.Model.Id);
            Assert.AreEqual("Test Item", result.Model.Name);
            Assert.IsNotNull(result.Json);
            Assert.AreEqual(responseContent, result.Json);
        }

        [TestMethod]
        public async Task Get_ReturnsCorrectPathAndJson()
        {
            // Arrange
            var responseContent = "{\"id\":1,\"name\":\"Test Item\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = MockRestServices.GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            var queryParams = new Dictionary<string, StringValues>()
            {
                { "page", "10" },
                { "status", "OPEN" }
            };

            // Act
            var result = await client.Get<MockTestObject>("test", queryParams, includeJson: true, cancellationToken: default);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
            Assert.IsNotNull(result.Model);
            Assert.AreEqual(1, result.Model.Id);
            Assert.AreEqual("Test Item", result.Model.Name);
            Assert.IsNotNull(result.Json);
            Assert.AreEqual(responseContent, result.Json);
            Assert.IsNotNull(result.RequestUrl);
            Assert.AreEqual("https://httpbin.org/test?page=10&status=OPEN", result.RequestUrl.AbsoluteUri);
        }

        [TestMethod]
        public async Task Get_ReturnsNotFoundResponse()
        {
            // Arrange
            var responseMessage = new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent("", Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get<MockTestObject>("test/path", includeJson: false, cancellationToken: TestContext.CancellationToken, "none", "existing", "endpoint");

            // Assert
            Assert.IsNotNull(result);
            Assert.IsFalse(result.Success);
            Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
            Assert.IsNull(result.Model);
            Assert.IsTrue(string.IsNullOrEmpty(result.Json));
            Assert.IsNotNull(result.ErrorMessage);
            Assert.IsNotNull(result.RequestUrl);
            Assert.AreEqual("https://httpbin.org/test/path/none/existing/endpoint", result.RequestUrl.AbsoluteUri);
        }

        [TestMethod]
        public async Task Post_ReturnsSuccessResponse()
        {
            // Arrange
            var requestModel = new MockTestObject() { Id = 2, Name = "New Item" };
            var responseContent = "{\"id\":2,\"name\":\"New Item\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Post<MockTestObject>("test/path", requestModel, cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
            Assert.IsNotNull(result.Model);
            Assert.AreEqual(2, result.Model.Id);
            Assert.AreEqual("New Item", result.Model.Name);
            Assert.IsTrue(string.IsNullOrEmpty(result.Json));
        }

        [TestMethod]
        public async Task Send_ReturnsSuccessResponse()
        {
            // Arrange
            var requestModel = new MockTestObject() { Id = 2, Name = "New Item" };
            var responseContent = "{\"id\":2,\"name\":\"New Item\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            var queryParams = new Dictionary<string, StringValues>()
            {
                { "page", "10" },
                { "status", "OPEN" }
            };

            // Act
            var result = await client.Send<MockTestObject>(HttpMethod.Post, "testpath", requestModel, queryParams, cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
            Assert.IsNotNull(result.RequestUrl);
            Assert.AreEqual("https://httpbin.org/testpath?page=10&status=OPEN", result.RequestUrl.AbsoluteUri);
            Assert.IsNotNull(result.Model);
            Assert.AreEqual(2, result.Model.Id);
            Assert.AreEqual("New Item", result.Model.Name);
            Assert.IsTrue(string.IsNullOrEmpty(result.Json));
        }

        [TestMethod]
        public async Task Get_HandlesHttpRequestException()
        {
            // Arrange
            var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
            handlerMock
               .Protected()
               .Setup<Task<HttpResponseMessage>>(
                  "SendAsync",
                  ItExpr.IsAny<HttpRequestMessage>(),
                  ItExpr.IsAny<CancellationToken>()
               )
               .ThrowsAsync(new HttpRequestException(HttpRequestError.ConnectionError, "Request timed out", null, HttpStatusCode.RequestTimeout))
            .Verifiable();


            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("https://api.example.com/")
            };

            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get<MockTestObject>("test/path", includeJson: false, CancellationToken.None, "1");

            // Assert
            Assert.IsNotNull(result);
            Assert.IsFalse(result.Success);
            Assert.AreEqual(HttpStatusCode.RequestTimeout, result.StatusCode);
            Assert.IsNull(result.Model);
            Assert.IsTrue(string.IsNullOrEmpty(result.Json));
            Assert.IsFalse(string.IsNullOrEmpty(result.ErrorMessage));
        }

        [TestMethod]
        public async Task Patch_ReturnsSuccessResponse()
        {
            // Arrange
            var patchModel = new MockTestObject { Name = "Updated Item" };
            var responseContent = "{\"id\":1,\"name\":\"Updated Item\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Patch<MockTestObject>("patch", patchModel, includeJson: true, cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
            Assert.IsNotNull(result.Model);
            Assert.AreEqual(1, result.Model.Id);
            Assert.AreEqual("Updated Item", result.Model.Name);
            Assert.IsNotNull(result.Json);
            Assert.AreEqual(responseContent, result.Json);
        }

        [TestMethod]
        public async Task Token_IsValid()
        {
            // Arrange
            var patchModel = new MockTestObject { Name = "Updated Item" };
            var responseContent = "{\"id\":1,\"name\":\"Updated Item\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Post<MockTestObject>("endpoint", patchModel, includeJson: true, cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsNotNull(result.Token);
            Assert.IsTrue(result.Token.IsValid);
            Assert.IsInstanceOfType(result.Token, typeof(MockAuthToken));
            Assert.AreEqual("mocked-token", result.Token.Token);
        }

        [TestMethod]
        public void Config_IsValid()
        {
            // Arrange
            var responseContent = "{\"id\":1,\"name\":\"Updated Item\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);


            var config = client.GetConfig();

            Assert.IsNotNull(config);

            Assert.AreEqual("Rest Test", config.ServiceName);
            Assert.AreEqual("https://httpbin.org/", config.ApiBaseUri.AbsoluteUri);
        }

        [TestMethod]
        public async Task PostFormEncoded_ReturnsSuccessResponse()
        {
            // Arrange
            var formData = new Dictionary<string, string>
            {
                { "key1", "value1" },
                { "key2", "value2" }
            };
            var responseContent = "{\"id\":3,\"name\":\"Form Item\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.PostFormEncoded<MockTestObject>("form/path", formData, cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
            Assert.IsNotNull(result.Model);
            Assert.AreEqual(3, result.Model.Id);
            Assert.AreEqual("Form Item", result.Model.Name);
        }

        [TestMethod]
        public async Task Delete_NoContent_ReturnsDefaultModelAndSuccess()
        {
            // Arrange
            var responseMessage = new HttpResponseMessage(HttpStatusCode.NoContent)
            {
                Content = new StringContent("", Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Delete<MockTestObject>("delete/path", includeJson: true, TestContext.CancellationToken, "42");

            // Assert
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
            Assert.IsNull(result.Model);
            Assert.AreEqual(string.Empty, result.Json);
        }

        [TestMethod]
        public async Task Get_GenericErrorResponse_DeserializesErrorModel()
        {
            // Arrange
            var errorJson = "{\"Id\":\"/test/err\",\"Code\":\"BadRequest\",\"StatusCode\":400,\"Message\":\"Bad things happened\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent(errorJson, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get<MockTestObject, ErrorResponse>(
                "test/err", includeJson: true, TestContext.CancellationToken);

            // Assert
            Assert.IsFalse(result.Success);
            Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);

            // raw JSON is always preserved
            Assert.AreEqual(errorJson, result.Json);

            // ErrorMessage defaults to the raw JSON
            Assert.AreEqual(errorJson, result.ErrorMessage);
        }

        [TestMethod]
        public async Task Get_HandlesTaskCanceledException_AsTimeout()
        {
            // Arrange
            var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
            handlerMock
               .Protected()
               .Setup<Task<HttpResponseMessage>>(
                  "SendAsync",
                  ItExpr.IsAny<HttpRequestMessage>(),
                  ItExpr.IsAny<CancellationToken>()
               )
               .ThrowsAsync(new TaskCanceledException("operation cancelled"))
               .Verifiable();

            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("https://api.example.com/")
            };

            // Use CancellationToken.None to ensure we hit the "Timeout" logic, 
            // not the "User Cancelled" logic
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get<MockTestObject>("timeout", includeJson: false, cancellationToken: CancellationToken.None);

            // Assert
            Assert.IsFalse(result.Success);

            // Match the actual string produced by RestClientBase
            Assert.IsNotNull(result.ErrorMessage);
            Assert.Contains("timed out", result.ErrorMessage);

            Assert.AreEqual(HttpStatusCode.RequestTimeout, result.StatusCode);
        }

        [TestMethod]
        public async Task Get_Rethrows_WhenUserCancels()
        {
            // Arrange
            var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
            handlerMock
               .Protected()
               .Setup<Task<HttpResponseMessage>>(
                  "SendAsync",
                  ItExpr.IsAny<HttpRequestMessage>(),
                  ItExpr.IsAny<CancellationToken>()
               )
               .ThrowsAsync(new TaskCanceledException()) // TaskCanceledException inherits from OperationCanceledException
               .Verifiable();

            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("https://api.example.com/")
            };
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            var cts = new CancellationTokenSource();
            cts.Cancel(); // Simulate user cancelling

            // This passes because TaskCanceledException is a valid derived type of OperationCanceledException
            await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            {
                await client.Get<MockTestObject>("path", cancellationToken: cts.Token);
            });
        }

        [TestMethod]
        public async Task Request_InvalidToken_ProducesErrorMessage()
        {
            // Arrange: make token invalid
            var badTokenService = new Mock<ITokenService>();
            badTokenService
                .Setup(s => s.GetAuthToken(It.IsAny<HttpClient>(), default))
                .ReturnsAsync(new OAuthToken { Token = "bad" } as IAccessToken);
            badTokenService
                .Setup(s => s.AddTokenToHeader(It.IsAny<HttpRequestHeaders>(), It.IsAny<IAccessToken>()));

            var okResponse = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"id\":1}", Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(okResponse);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, badTokenService.Object);

            // Act
            var result = await client.Get<MockTestObject>("any", cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsFalse(result.Success);
            Assert.StartsWith("Error connecting to service:", result.ErrorMessage);
        }

        [TestMethod]
        public void Client_DefaultHeaders_AcceptJsonAndUserAgentSet()
        {
            // Arrange
            var httpClient = GetMockedHttpClient(new HttpResponseMessage(HttpStatusCode.OK));
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var headers = client.Client.DefaultRequestHeaders;

            // Assert
            Assert.Contains(h => h.MediaType == MediaTypeNames.Application.Json, headers.Accept, "Missing Accept: application/json");
            Assert.IsNotEmpty(headers.UserAgent, "User-Agent was not added by AddHappydanceUserAgent()");
        }

        /// <summary>
        /// What happens if the API returns a 200 OK but the body contains total gibberish? 
        /// You want to ensure your JsonException catch block in Request actually handles this and returns a clean error wrapper instead of letting the app explode.
        /// </summary>
        /// <returns></returns>
        [TestMethod]
        public async Task Get_Generic_InvalidJsonResponse_ReturnsDeserialisationError()
        {
            // Arrange: Valid HTTP status but invalid JSON body
            var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{ invalid-json : [ }", Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = MockRestServices.GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get<MockTestObject>("test/path", cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsFalse(result.Success);
            Assert.AreEqual(HttpStatusCode.InternalServerError, result.StatusCode);
            Assert.IsNotNull(result.ErrorMessage);
            Assert.Contains("Error deserialising data", result.ErrorMessage);
        }


        [TestMethod]
        public async Task ProcessResponse_HydratesModel_WhenSerialiseOnErrorIsTrue()
        {
            // Arrange
            var responseContent = "{\"id\":99,\"name\":\"Partial Data\"}";
            var uri = new Uri("https://httpbin.org/test");
            var wrapper = new ResponseWrapper<MockTestObject>();

            // Create a 400 Bad Request response containing a valid body
            using var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };

            var httpClient = MockRestServices.GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act 
            // We call the newly public method directly
            await client.ProcessResponse<MockTestObject>(
                uri,
                wrapper,
                responseMessage,
                includeJson: false,
                serialiseOnError: true, // This is the magic toggle
                cancellationToken: CancellationToken.None);

            // Assert
            Assert.IsFalse(wrapper.Success, "Wrapper should still report failure for 400 status.");
            Assert.AreEqual(HttpStatusCode.BadRequest, wrapper.StatusCode);

            // The "Magic": Model is hydrated despite the error status
            Assert.IsNotNull(wrapper.Model, "Model should be populated because serialiseOnError was true.");
            Assert.AreEqual(99, wrapper.Model.Id);
            Assert.AreEqual("Partial Data", wrapper.Model.Name);
        }

        [TestMethod]
        public async Task Request_SetsCorrectVersionPolicy()
        {
            // Arrange
            HttpRequestMessage capturedRequest = null!;
            var handlerMock = new Mock<HttpMessageHandler>();
            handlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .Callback<HttpRequestMessage, CancellationToken>((r, c) => capturedRequest = r)
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK));

            var client = new MockRestClient(new HttpClient(handlerMock.Object), loggerMock.Object, configOptions);

            // Act
            await client.Get<MockTestObject>("test", cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsNotNull(capturedRequest);
            Assert.AreEqual(HttpVersionPolicy.RequestVersionOrHigher, capturedRequest.VersionPolicy);
        }

        [TestMethod]
        public async Task ProcessResponse_DoesNotHydrateModel_ByHeadersDefault()
        {
            // Arrange
            var responseMessage = new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent("{\"id\":1}", Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var wrapper = new ResponseWrapper<MockTestObject>();
            var client = new MockRestClient(GetMockedHttpClient(responseMessage), loggerMock.Object, configOptions);

            // Act (serialiseOnError defaults to false)
            await client.ProcessResponse(new Uri("http://api"), wrapper, responseMessage, includeJson: false, cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsNull(wrapper.Model, "Model should remain null on error by default.");
        }

        [TestMethod]
        public async Task Get_Raw_ReturnsSuccessResponse()
        {
            // Arrange
            var responseContent = "{\"id\":1,\"name\":\"Test Item\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get("test/path", CancellationToken.None, "1");

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
            Assert.AreEqual(responseContent, result.Json);
            Assert.AreEqual(responseContent, result.Model);
            Assert.IsNotNull(result.RequestUrl);
            Assert.AreEqual("https://httpbin.org/test/path/1", result.RequestUrl.AbsoluteUri);
        }

        [TestMethod]
        public async Task Get_Raw_ReturnsCorrectPathAndJson()
        {
            // Arrange
            var responseContent = "{\"id\":1,\"name\":\"Test Item\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            var queryParams = new Dictionary<string, StringValues>()
            {
                { "page", "10" },
                { "status", "OPEN" }
            };

            // Act
            var result = await client.Get("test", queryParams, CancellationToken.None);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
            Assert.AreEqual(responseContent, result.Json);
            Assert.AreEqual(responseContent, result.Model);
            Assert.IsNotNull(result.RequestUrl);
            Assert.AreEqual("https://httpbin.org/test?page=10&status=OPEN", result.RequestUrl.AbsoluteUri);
        }

        [TestMethod]
        public async Task Get_Raw_InvalidJsonResponse_StillReturnsSuccess()
        {
            // Arrange
            var responseContent = "{ invalid-json : [ }";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get("test/path", CancellationToken.None);

            // Assert
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
            Assert.AreEqual(responseContent, result.Json);
            Assert.AreEqual(responseContent, result.Model);
            Assert.IsTrue(string.IsNullOrEmpty(result.ErrorMessage));
        }

        [TestMethod]
        public async Task Get_Raw_NoContent_ReturnsEmptyStringsAndSuccess()
        {
            // Arrange
            var responseMessage = new HttpResponseMessage(HttpStatusCode.NoContent)
            {
                Content = new StringContent(string.Empty, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get("empty/path", CancellationToken.None);

            // Assert
            Assert.IsTrue(result.Success);
            Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
            Assert.AreEqual(string.Empty, result.Json);
            Assert.AreEqual(string.Empty, result.Model);
        }

        [TestMethod]
        public async Task Get_Raw_ReturnsNotFoundResponse()
        {
            // Arrange
            var errorJson = "{\"error\":\"missing\"}";
            var responseMessage = new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent(errorJson, Encoding.UTF8, MediaTypeNames.Application.Json)
            };
            var httpClient = GetMockedHttpClient(responseMessage);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get("missing/path", CancellationToken.None);

            // Assert
            Assert.IsFalse(result.Success);
            Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
            Assert.IsNull(result.Model);
            Assert.AreEqual(errorJson, result.Json);
            Assert.IsFalse(string.IsNullOrEmpty(result.ErrorMessage));
            Assert.IsNotNull(result.RequestUrl);
            Assert.AreEqual("https://httpbin.org/missing/path", result.RequestUrl.AbsoluteUri);
        }

        [TestMethod]
        public async Task Get_Raw_HandlesHttpRequestException()
        {
            // Arrange
            var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
            handlerMock
               .Protected()
               .Setup<Task<HttpResponseMessage>>(
                  "SendAsync",
                  ItExpr.IsAny<HttpRequestMessage>(),
                  ItExpr.IsAny<CancellationToken>())
               .ThrowsAsync(new HttpRequestException(
                   HttpRequestError.ConnectionError,
                   "Request timed out",
                   null,
                   HttpStatusCode.RequestTimeout))
               .Verifiable();

            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("https://api.example.com/")
            };

            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get("test/path", CancellationToken.None, "1");

            // Assert
            Assert.IsNotNull(result);
            Assert.IsFalse(result.Success);
            Assert.AreEqual(HttpStatusCode.RequestTimeout, result.StatusCode);
            Assert.IsNull(result.Model);
            Assert.IsTrue(string.IsNullOrEmpty(result.Json));
            Assert.IsFalse(string.IsNullOrEmpty(result.ErrorMessage));
        }

        [TestMethod]
        public async Task Get_Raw_HandlesTaskCanceledException_AsTimeout()
        {
            // Arrange
            var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
            handlerMock
               .Protected()
               .Setup<Task<HttpResponseMessage>>(
                  "SendAsync",
                  ItExpr.IsAny<HttpRequestMessage>(),
                  ItExpr.IsAny<CancellationToken>())
               .ThrowsAsync(new TaskCanceledException("operation cancelled"))
               .Verifiable();

            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("https://api.example.com/")
            };

            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            // Act
            var result = await client.Get("timeout", CancellationToken.None);

            // Assert
            Assert.IsFalse(result.Success);
            Assert.AreEqual(HttpStatusCode.RequestTimeout, result.StatusCode);
            Assert.IsNotNull(result.ErrorMessage);
            Assert.Contains("timed out", result.ErrorMessage);
        }

        [TestMethod]
        public async Task Get_Raw_Rethrows_WhenUserCancels()
        {
            // Arrange
            var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
            handlerMock
               .Protected()
               .Setup<Task<HttpResponseMessage>>(
                  "SendAsync",
                  ItExpr.IsAny<HttpRequestMessage>(),
                  ItExpr.IsAny<CancellationToken>())
               .ThrowsAsync(new TaskCanceledException())
               .Verifiable();

            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("https://api.example.com/")
            };

            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions, tokenServiceMock.Object);

            var cts = new CancellationTokenSource();
            cts.Cancel();

            // Act / Assert
            await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            {
                await client.Get("path", cts.Token);
            });
        }

        [TestMethod]
        public async Task RequestRaw_SetsCorrectVersionPolicy()
        {
            // Arrange
            HttpRequestMessage capturedRequest = null!;

            var handlerMock = new Mock<HttpMessageHandler>();
            handlerMock
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .Callback<HttpRequestMessage, CancellationToken>((request, _) => capturedRequest = request)
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"ok\":true}", Encoding.UTF8, MediaTypeNames.Application.Json)
                });

            var httpClient = new HttpClient(handlerMock.Object);
            var client = new MockRestClient(httpClient, loggerMock.Object, configOptions);

            // Act
            await client.Get("test", TestContext.CancellationToken);

            // Assert
            Assert.IsNotNull(capturedRequest);
            Assert.AreEqual(HttpVersionPolicy.RequestVersionOrHigher, capturedRequest.VersionPolicy);
        }

    }
}
