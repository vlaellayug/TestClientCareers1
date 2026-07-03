using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Xml.Serialization;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Ats.WorkdayDirect.Auth;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Rest;
using Ph.Ats.WorkdayDirect.Soap;
using Ph.Import.Ats.WorkdayDirect;

namespace Ph.Ats.WorkdayDirect.Tests.Import;

/// <summary>
/// Tests for Workday around "too many request" retries, concurrent token fetches, and request throttling. 
/// These tests use a custom DelegatingHandler to simulate Workday responses and verify that the retry and throttling logic behaves as expected under various conditions.
/// </summary>
[TestClass]
public class WorkdayResilienceTests
{
    [TestMethod]
    public async Task GetAccessTokenAsync_WhenWorkdayReturnsTooManyRequests_RetriesAndSucceeds()
    {
        var callCount = 0;
        var client = CreatePolicyWrappedClient(
            new DelegateHttpMessageHandler((request, _) =>
            {
                var attempt = Interlocked.Increment(ref callCount);
                HttpResponseMessage response = attempt < 3
                    ? CreateJsonResponse(HttpStatusCode.TooManyRequests, """{"error":"too_many_requests"}""")
                    : CreateJsonResponse(HttpStatusCode.OK, """{"access_token":"token-123","token_type":"Bearer","refresh_token":"refresh-pl","expires_in":3600}""");

                response.RequestMessage = request;
                return Task.FromResult(response);
            }),
            "Auth");

        var service = CreateAuthService(client);

        var token = await service.GetAccessTokenAsync("pl", cancellationToken: TestContext.CancellationToken);

        token.Should().Be("token-123");
        callCount.Should().Be(3);
    }

    [TestMethod]
    public async Task GetAccessTokenAsync_WhenResponseIsNonRetriable_FailsFast()
    {
        var callCount = 0;
        var client = CreatePolicyWrappedClient(
            new DelegateHttpMessageHandler((request, _) =>
            {
                Interlocked.Increment(ref callCount);
                var response = CreateJsonResponse(HttpStatusCode.BadRequest, """{"error":"invalid_request"}""");
                response.RequestMessage = request;
                return Task.FromResult(response);
            }),
            "Auth");

        var service = CreateAuthService(client);

        var act = async () => await service.GetAccessTokenAsync("pl", useCache: false, TestContext.CancellationToken);

        await act.Should().ThrowAsync<WorkdayAuthException>()
            .WithMessage("*BadRequest*");
        callCount.Should().Be(1);
    }

    [TestMethod]
    public async Task GetAccessTokenAsync_WhenCalledConcurrently_OnlyFetchesTokenOnce()
    {
        var callCount = 0;
        var client = new HttpClient(new DelegateHttpMessageHandler(async (request, cancellationToken) =>
        {
            Interlocked.Increment(ref callCount);
            await Task.Delay(100, cancellationToken);

            var response = CreateJsonResponse(HttpStatusCode.OK, """{"access_token":"token-shared","token_type":"Bearer","refresh_token":"refresh-pl","expires_in":3600}""");
            response.RequestMessage = request;
            return response;
        }))
        {
            BaseAddress = new Uri("https://example.test/")
        };

        var service = CreateAuthService(client);
        var tasks = Enumerable.Range(0, 10)
            .Select(_ => service.GetAccessTokenAsync("pl", cancellationToken: TestContext.CancellationToken))
            .ToArray();

        var tokens = await Task.WhenAll(tasks);

        tokens.Should().OnlyContain(token => token == "token-shared");
        callCount.Should().Be(1);
    }

    [TestMethod]
    public async Task WorkdayRestClient_WhenWorkdayReturnsTooManyRequests_RetriesAndSucceeds()
    {
        var callCount = 0;
        var client = CreatePolicyWrappedClient(
            new DelegateHttpMessageHandler((request, _) =>
            {
                var attempt = Interlocked.Increment(ref callCount);
                HttpResponseMessage response = attempt == 1
                    ? CreateJsonResponse(HttpStatusCode.TooManyRequests, """{"error":"too_many_requests"}""")
                    : CreateJsonResponse(HttpStatusCode.OK, """{"name":"ready"}""");

                response.RequestMessage = request;
                return Task.FromResult(response);
            }),
            "REST");

        var restClient = new WorkdayRestClient(client, NullLogger<WorkdayRestClient>.Instance);

        var response = await restClient.GetJson<TestJsonPayload>(new Uri("https://example.test/api/person"), cancellationToken: TestContext.CancellationToken);

        response.Success.Should().BeTrue();
        response.Data.Should().NotBeNull();
        response.Data!.Name.Should().Be("ready");
        callCount.Should().Be(2);
    }

    [TestMethod]
    public async Task WorkdaySoapClient_WhenWorkdayReturnsTooManyRequests_RetriesAndSucceeds()
    {
        var callCount = 0;
        var client = CreatePolicyWrappedClient(
            new DelegateHttpMessageHandler((request, _) =>
            {
                var attempt = Interlocked.Increment(ref callCount);
                HttpResponseMessage response = attempt == 1
                    ? new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                    {
                        Content = new StringContent("too_many_requests", Encoding.UTF8, "text/plain")
                    }
                    : new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(
                            """<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/"><soapenv:Body><TestResponse><Value>ok</Value></TestResponse></soapenv:Body></soapenv:Envelope>""",
                            Encoding.UTF8,
                            "text/xml")
                    };

                response.RequestMessage = request;
                return Task.FromResult(response);
            }),
            "SOAP");

        var templateLoader = new Mock<IXmlTemplateLoader>();
        templateLoader
            .Setup(loader => loader.LoadXmlTemplateAsync("folder", "template.xml", It.IsAny<CancellationToken>()))
            .ReturnsAsync("<Request />");

        var soapClient = new WorkdaySoapClient(
            client,
            templateLoader.Object,
            Options.Create(CreateWorkdayConfig()),
            NullLogger<WorkdaySoapClient>.Instance);

        var response = await soapClient.MakeRequestAsync<TestSoapPayload>(
            new Uri("https://example.test/service"),
            "folder",
            "template.xml", ct: TestContext.CancellationToken);

        response.Success.Should().BeTrue();
        response.Data.Should().NotBeNull();
        response.Data!.Value.Should().Be("ok");
        callCount.Should().Be(2);
    }

    [TestMethod]
    public async Task RetryPolicy_WhenRetryAfterHeaderPresent_WaitsBeforeRetrying()
    {
        var callCount = 0;
        var client = CreatePolicyWrappedClient(
            new DelegateHttpMessageHandler((request, _) =>
            {
                var attempt = Interlocked.Increment(ref callCount);
                HttpResponseMessage response;

                if (attempt == 1)
                {
                    response = CreateJsonResponse(HttpStatusCode.TooManyRequests, """{"error":"too_many_requests"}""");
                    response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromMilliseconds(200));
                }
                else
                {
                    response = CreateJsonResponse(HttpStatusCode.OK, """{"name":"ready"}""");
                }

                response.RequestMessage = request;
                return Task.FromResult(response);
            }),
            "REST");

        var restClient = new WorkdayRestClient(client, NullLogger<WorkdayRestClient>.Instance);
        var stopwatch = Stopwatch.StartNew();

        var response = await restClient.GetJson<TestJsonPayload>(new Uri("https://example.test/api/person"), cancellationToken: TestContext.CancellationToken);

        stopwatch.Stop();

        response.Success.Should().BeTrue();
        callCount.Should().Be(2);
        stopwatch.Elapsed.Should().BeGreaterThan(TimeSpan.FromMilliseconds(150));
    }

    [TestMethod]
    public async Task WorkdayRequestThrottleHandler_LimitsConcurrentRequests()
    {
        var activeRequests = 0;
        var maxActiveRequests = 0;
        var throttle = new WorkdayRequestThrottle(
            Options.Create(new WorkdayConfig
            {
                DefaultLanguageCode = "en_US",
                Auth = new WorkdayAuth { ClientId = "client", ClientSecret = "secret" },
                RefreshTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["en_US"] = "refresh-token" },
                Endpoints = CreateEndpoints(),
                Mapping = new WorkdayMapping(),
                Apply = new WorkdayApply(),
                Resilience = new WorkdayResilience { MaxConcurrentRequests = 2, RetryCount = 0, BaseRetryDelayMs = 10, MaxRetryDelayMs = 50 },
                XmlTemplatesRootPath = "App_Plugins/Workday",
                JobPostingSiteId = "External"
            }),
            NullLogger<WorkdayRequestThrottle>.Instance);

        var innerHandler = new DelegateHttpMessageHandler(async (request, cancellationToken) =>
        {
            var currentActive = Interlocked.Increment(ref activeRequests);
            UpdateMaxConcurrency(ref maxActiveRequests, currentActive);

            await Task.Delay(100, cancellationToken);

            Interlocked.Decrement(ref activeRequests);

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
                RequestMessage = request
            };

            return response;
        });

        var throttleHandler = new WorkdayRequestThrottleHandler(throttle, NullLogger<WorkdayRequestThrottleHandler>.Instance)
        {
            InnerHandler = innerHandler
        };

        var client = new HttpClient(throttleHandler);
        var tasks = Enumerable.Range(0, 6)
            .Select(_ => client.GetAsync("https://example.test/resource", TestContext.CancellationToken))
            .ToArray();

        await Task.WhenAll(tasks);

        maxActiveRequests.Should().BeLessThanOrEqualTo(2);
    }

    private static WorkdayAuthService CreateAuthService(HttpClient client)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var config = CreateWorkdayConfig();
        var clientFactory = new StubHttpClientFactory(client);

        return new WorkdayAuthService(clientFactory, cache, Options.Create(config), NullLogger<WorkdayAuthService>.Instance);
    }

    private static WorkdayConfig CreateWorkdayConfig()
    {
        var config = new WorkdayConfig
        {
            DefaultLanguageCode = "en_US",
            Auth = new WorkdayAuth { ClientId = "client-id", ClientSecret = "client-secret" },
            RefreshTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["en_US"] = "refresh-en",
                ["pl"] = "refresh-pl"
            },
            Endpoints = CreateEndpoints(),
            Mapping = new WorkdayMapping(),
            Apply = new WorkdayApply(),
            Resilience = new WorkdayResilience
            {
                MaxConcurrentRequests = 4,
                RetryCount = 3,
                BaseRetryDelayMs = 50,
                MaxRetryDelayMs = 200
            },
            XmlTemplatesRootPath = "App_Plugins/Workday",
            JobPostingSiteId = "External"
        };

        config.Endpoints.Freeze();
        return config;
    }

    private static WorkdayEndpoints CreateEndpoints() =>
        new()
        {
            ServiceBase = new Uri("https://example.test/ccx/"),
            Tenant = "tenant",
            Soap = new SoapConfig(),
            Rest = new RestConfig { Services = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["person"] = "4" } },
            Raas = new RaaSConfig { QuestionnaireReport = new Uri("https://example.test/report") }
        };

    private static HttpClient CreatePolicyWrappedClient(HttpMessageHandler innerHandler, string clientFamily)
    {
        var resilience = new WorkdayResilience
        {
            MaxConcurrentRequests = 4,
            RetryCount = 3,
            BaseRetryDelayMs = 50,
            MaxRetryDelayMs = 250
        };

        var timeoutHandler = new PolicyHttpMessageHandler(WorkdayHttpResiliencePolicies.CreateTimeoutPolicy())
        {
            InnerHandler = innerHandler
        };
        var circuitHandler = new PolicyHttpMessageHandler(WorkdayHttpResiliencePolicies.CreateCircuitBreakerPolicy(NullLogger.Instance, clientFamily))
        {
            InnerHandler = timeoutHandler
        };
        var retryHandler = new PolicyHttpMessageHandler(WorkdayHttpResiliencePolicies.CreateRetryPolicy(NullLogger.Instance, resilience, clientFamily))
        {
            InnerHandler = circuitHandler
        };

        return new HttpClient(retryHandler)
        {
            BaseAddress = new Uri("https://example.test/")
        };
    }

    private static HttpResponseMessage CreateJsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private static void UpdateMaxConcurrency(ref int maxActiveRequests, int currentActive)
    {
        while (true)
        {
            var snapshot = maxActiveRequests;
            if (snapshot >= currentActive)
            {
                return;
            }

            if (Interlocked.CompareExchange(ref maxActiveRequests, currentActive, snapshot) == snapshot)
            {
                return;
            }
        }
    }

    private sealed class StubHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class DelegateHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await handler(request, cancellationToken);
            response.RequestMessage ??= request;
            return response;
        }
    }

    public sealed class TestJsonPayload
    {
        public string? Name { get; set; }
    }

    [XmlRoot("TestResponse")]
    public sealed class TestSoapPayload
    {
        [XmlElement("Value")]
        public string? Value { get; set; }
    }

    public TestContext TestContext { get; set; }
}
