using System.Net;
using System.Net.Mime;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Ph.Ats.SmartRecruiters.HttpRest;
using Ph.Ats.SmartRecruiters.Services;
using Ph.BasePackage.Models;
using Ph.Rest;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SmartRecruiters.Tests
{
    internal static class SmartRecruitersTestFactory
    {
        public static JobsService CreateJobsService(QueueHttpMessageHandler handler, SmartConfig? config = null)
        {
            var options = Options.Create(config ?? CreateConfig());
            var restClient = new SmartRestClient(
                new HttpClient(handler),
                NullLogger<SmartRestClient>.Instance,
                options,
                new EmptyTokenService());

            return new JobsService(restClient, NullLogger<JobsService>.Instance, options, new NoOpImportHubClientService());
        }

        public static PostingService CreatePostingService(QueueHttpMessageHandler handler, SmartConfig? config = null)
        {
            var options = Options.Create(config ?? CreateConfig());
            var restClient = new SmartRestClient(
                new HttpClient(handler),
                NullLogger<SmartRestClient>.Instance,
                options,
                new EmptyTokenService());

            return new PostingService(restClient, NullLogger<PostingService>.Instance, options, new NoOpImportHubClientService());
        }

        public static SmartConfig CreateConfig() => new()
        {
            ApiBaseUri = new Uri("https://api.smartrecruiters.test/"),
            ApiKey = "test-api-key",
            ClientId = "test-client-id",
            CompanyIdentifier = "happydance",
            MaxIterations = 5,
            MinExpectedJobs = 1
        };

        public static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, MediaTypeNames.Application.Json)
        };
    }

    internal sealed class QueueHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> responses;

        public QueueHttpMessageHandler(params HttpResponseMessage[] responses)
        {
            this.responses = new Queue<HttpResponseMessage>(responses);
        }

        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(new HttpRequestMessage(request.Method, request.RequestUri)
            {
                Version = request.Version,
                VersionPolicy = request.VersionPolicy
            });

            if (responses.Count == 0)
            {
                throw new InvalidOperationException($"No response queued for {request.RequestUri}");
            }

            return Task.FromResult(responses.Dequeue());
        }
    }

    internal sealed class NoOpImportHubClientService : IImportHubClientService
    {
        public Task SendAlertAsync(AlertModel alert, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendAlertsAsync(IEnumerable<AlertModel> alerts, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendErrorAlertAsync(string message, Exception? ex = null, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendImportMessageAsync<TObject>(TObject item, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendInfoAlertAsync(string message, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendMessageAsync<TObject>(string name, TObject item, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendSuccessAlertAsync(string message, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendWarningAlertAsync(string message, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
