using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.ImageCrops.Configuration;

namespace Ph.ImageCrops.Services
{
    /// <summary>
    /// Service for purging Cloudflare CDN cache
    /// </summary>
    public interface ICloudflareCachePurgeService
    {
        /// <summary>
        /// Purge specific URLs from Cloudflare cache
        /// </summary>
        /// <param name="urls">URLs to purge (max 30 per batch, handled automatically)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        Task PurgeUrlsAsync(IEnumerable<string> urls, CancellationToken cancellationToken = default);

        /// <summary>
        /// Whether cache purging is enabled and configured
        /// </summary>
        bool IsEnabled { get; }
    }

    public class CloudflareCachePurgeService : ICloudflareCachePurgeService
    {
        private const int MaxUrlsPerRequest = 30;
        private const string CloudflareApiBaseUrl = "https://api.cloudflare.com/client/v4";

        private readonly CloudflareCachePurgeConfig config;
        private readonly IHttpClientFactory httpClientFactory;
        private readonly ILogger<CloudflareCachePurgeService> logger;

        public CloudflareCachePurgeService(
            IOptions<CloudflareCachePurgeConfig> config,
            IHttpClientFactory httpClientFactory,
            ILogger<CloudflareCachePurgeService> logger)
        {
            this.config = config.Value;
            this.httpClientFactory = httpClientFactory;
            this.logger = logger;
        }

        public bool IsEnabled =>
            config.Enabled &&
            !string.IsNullOrEmpty(config.ZoneId) &&
            !string.IsNullOrEmpty(config.ApiToken);

        public async Task PurgeUrlsAsync(IEnumerable<string> urls, CancellationToken cancellationToken = default)
        {
            if (!IsEnabled)
            {
                return;
            }

            var urlList = urls.ToList();
            if (urlList.Count == 0)
            {
                return;
            }

            logger.LogInformation("Purging {Count} URLs from Cloudflare cache", urlList.Count);

            // Batch URLs (max 30 per request per Cloudflare API limits)
            foreach (var batch in urlList.Chunk(MaxUrlsPerRequest))
            {
                await PurgeBatchAsync(batch, cancellationToken);
            }
        }

        private async Task PurgeBatchAsync(IEnumerable<string> urls, CancellationToken cancellationToken)
        {
            var urlsList = urls.ToList();

            try
            {
                using var httpClient = httpClientFactory.CreateClient();

                var requestUrl = $"{CloudflareApiBaseUrl}/zones/{config.ZoneId}/purge_cache";
                var payload = new { files = urlsList };

                using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.ApiToken);
                request.Content = JsonContent.Create(payload);

                var response = await httpClient.SendAsync(request, cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    logger.LogDebug("Successfully purged {Count} URLs from Cloudflare cache", urlsList.Count);
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                    logger.LogWarning(
                        "Failed to purge Cloudflare cache. Status: {StatusCode}, Response: {Response}",
                        response.StatusCode, errorContent);
                }
            }
            catch (OperationCanceledException)
            {
                logger.LogDebug("Cloudflare cache purge was cancelled");
                throw;
            }
            catch (Exception ex)
            {
                // Log but don't throw - cache purge failure shouldn't fail crop generation
                logger.LogError(ex, "Error purging Cloudflare cache for {Count} URLs", urlsList.Count);
            }
        }
    }
}
