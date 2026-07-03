using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ph.Rest;
using static Ph.Tests.RestClient.MockRestServices;

namespace Ph.Tests.RestClient
{
    /// <summary>
    /// REST client integration tests
    /// </summary>
    public class RestClientIntegrationTestBase : WebApplicationFactory<RestClientIntegrationTestBase.EmptyStartup>
    {
        public class EmptyStartup { }

        // This tells the factory NOT to look for a Program.cs in another project and just build a fresh, empty host here.
        // We use it to build an in-memory test server with custom endpoints for testing our RestClient.
        protected override IHostBuilder CreateHostBuilder()
        {
            return Host.CreateDefaultBuilder()
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseTestServer();
                    webBuilder.Configure(app =>
                    {
                        // 1. Enable Routing
                        app.UseRouting();

                        // 2. Define Endpoints
                        app.UseEndpoints(endpoints =>
                        {
                            // GET with Route Param
                            endpoints.MapGet("/api/v1/test/{id}", async context =>
                            {
                                var id = context.Request.RouteValues["id"]?.ToString();
                                await context.Response.WriteAsJsonAsync(new { Id = int.Parse(id ?? "0"), Name = "Integration Test" });
                            });

                            // SLOW Endpoint for Timeout Testing
                            endpoints.MapGet("/api/v1/slow", async context =>
                            {
                                // Pass context.RequestAborted here!
                                // This allows the server to actually "abort" when the client times out.
                                await Task.Delay(5000, context.RequestAborted);
                                await context.Response.WriteAsJsonAsync(new { Name = "Finally Done" });
                            });

                            // ERROR Endpoint for ErrorModel Testing
                            endpoints.MapPost("/api/v1/validation-fail", async context =>
                            {
                                context.Response.StatusCode = 400;
                                await context.Response.WriteAsJsonAsync(new { Code = "INVALID_NAME", Message = "Name is required" });
                            });

                            // ECHO Endpoint for POST Testing
                            endpoints.MapPost("/api/v1/echo", async context =>
                            {
                                var body = await context.Request.ReadFromJsonAsync<dynamic>();
                                await context.Response.WriteAsJsonAsync(new { Received = body, Status = "Success" });
                            });
                        });
                    });
                });
        }

        public HttpClient CreateMockedClient() => CreateClient();
    }

    [TestClass]
    public class RestClientIntegrationTests : RestClientIntegrationTestBase
    {
        private readonly Mock<ILogger<RestClientBase>> _loggerMock = new();

        // Helper to build the client with fresh, non-null dependencies
        private MockRestClient GetClient(HttpClient? httpClient = null)
        {
            var client = httpClient ?? CreateMockedClient();

            // Ensure config is fresh and points to the CURRENT test server address
            var config = new TestRestConfig { ApiBaseUri = client.BaseAddress! };
            var options = Options.Create<IRestConfig>(config);

            return new MockRestClient(client, _loggerMock.Object, options);
        }

        [TestMethod]
        public async Task Get_HandlesServerTimeout_RethrowsOnManualCancel()
        {
            // Arrange
            var restClient = GetClient();
            using var cts = new CancellationTokenSource();
            cts.CancelAfter(100); // Trigger a manual cancellation

            // Act & Assert
            // We expect a throw because client re-throws manual cancellations
            await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            {
                await restClient.Get<MockTestObject>("api/v1/slow", cancellationToken: cts.Token);
            });
        }

        [TestMethod]
        public async Task Post_PopulatesErrorModel_OnBadRequest()
        {
            // Arrange
            var restClient = GetClient();

            // Act
            var result = await restClient.Post<MockTestObject, ErrorResponse>("api/v1/validation-fail", new { Name = "" }, cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsFalse(result.Success);
            Assert.IsNotNull(result.ErrorModel);
            Assert.AreEqual("INVALID_NAME", result.ErrorModel.Code);
        }

        [TestMethod]
        public async Task Post_SendsData_AndDeserializesResponse()
        {
            // Arrange
            var restClient = GetClient();
            var myItem = new { Id = 123, Name = "Echo Test" };

            // Act
            var result = await restClient.Post<dynamic>("api/v1/echo", myItem, includeJson: true, cancellationToken: TestContext.CancellationToken);

            // Assert
            Assert.IsTrue(result.Success);

            var doc = (System.Text.Json.JsonElement)result.Model!;

            // 1. "received" is lowercase (from the anonymous wrapper in MapPost)
            var received = doc.GetProperty("received");

            // 2. "Id" and "Name" are UPPERCASE (from the serialized MockTestObject)
            var id = received.GetProperty("Id").GetInt32();
            var name = received.GetProperty("Name").GetString();

            Assert.AreEqual(123, id);
            Assert.AreEqual("Echo Test", name);
        }

        public TestContext TestContext { get; set; } = null!;
    }
}
