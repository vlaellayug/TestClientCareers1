using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.Dashboards.Models;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Ph.Dashboards.Services
{
    /// <summary>
    /// Service for making content grader requests with an HTTP client
    /// </summary>
    public sealed class ContentGraderClientService
    {
        private readonly HttpClient client;
        private readonly IOptions<ContentGraderConfig> config;

        public ContentGraderClientService(HttpClient client, IOptions<ContentGraderConfig> config)
        {
            this.client = client ?? throw new ArgumentNullException(nameof(client));
            this.config = config ?? throw new ArgumentNullException(nameof(config));

            this.client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", config.Value.Token);
        }

        /// <summary>
        /// Grades the given grader request and returns the raw JSON
        /// </summary>
        /// <param name="request">The content request</param>
        /// <param name="delayMilliseconds">Short delay in milliseconds added to request</param>
        /// <returns>Raw JSON string</returns>
        /// <exception cref="HttpRequestException">If the grader is not configured</exception>
        public async Task<string> GradeContent(GraderRequestItem request, int delayMilliseconds = 100, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(config.Value.Url))
            {
                throw new HttpRequestException("The job grader is not currently enabled", null, System.Net.HttpStatusCode.ServiceUnavailable);
            }

            var json = JsonSerializer.Serialize(request);
            var stringContent = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync(config.Value.Url, stringContent, cancellationToken);

            await Task.Delay(delayMilliseconds, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadAsStringAsync(cancellationToken);
            }

            return string.Empty;
        }
    }
}
