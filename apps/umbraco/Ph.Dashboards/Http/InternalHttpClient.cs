using Microsoft.Extensions.Logging;

namespace Ph.Dashboards.Http
{
    /// <summary>
    /// HttpClient wrapper for internal requests with detailed diagnostic logging
    /// </summary>
    public class InternalHttpClient
    {
        protected readonly HttpClient httpClient;
        private readonly ILogger<InternalHttpClient> logger;

        public InternalHttpClient(HttpClient httpClient, ILogger<InternalHttpClient> logger)
        {
            this.httpClient = httpClient;
            this.logger = logger;
        }

        public async Task<string> GetContentAsync(string? requestUri, CancellationToken cancellationToken = default)
        {
            try
            {
                // Using GetAsync allows us to keep the response object for inspection
                using var response = await httpClient.GetAsync(requestUri, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);

                    // Extract the headers we SENT
                    var sentHeaders = string.Join(" | ", response.RequestMessage?.Headers
                        .Select(h => $"{h.Key}: {string.Join(",", h.Value)}") ?? []);

                    // Extract the headers we RECEIVED
                    var receivedHeaders = string.Join(" | ", response.Headers
                        .Select(h => $"{h.Key}: {string.Join(",", h.Value)}"));

                    // Log everything in one diagnostic block
                    logger.LogError(
                        "HTTP Error {StatusCode} for {Uri}\n" +
                        "SENT HEADERS: {SentHeaders}\n" +
                        "RECEIVED HEADERS: {ReceivedHeaders}\n" +
                        "ERROR BODY: {ErrorBody}",
                        (int)response.StatusCode,
                        requestUri,
                        sentHeaders,
                        receivedHeaders,
                        errorContent.Length > 2000 ? errorContent[..2000] : errorContent);

                    response.EnsureSuccessStatusCode();
                }

                return await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (HttpRequestException)
            {
                // Re-throw so OpenAIUmbracoService catch block handles it
                throw;
            }
            catch (Exception ex)
            {
                logger.LogCritical(ex, "Uncaught exception in InternalHttpClient for URI: {Uri}", requestUri);
                throw;
            }
        }
    }
}