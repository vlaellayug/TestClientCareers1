using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Services;

namespace Ph.Modules.Webhooks
{
    public class WebhookUrlRewriterService : BackgroundService
    {
        private readonly IWebhookService webhookService;
        private readonly IOptions<FrontendConfig> frontendConfig;
        private readonly IOptions<FeaturesConfig> featuresConfig;
        private readonly ILogger<WebhookUrlRewriterService> logger;

        public WebhookUrlRewriterService(IWebhookService webhookService, IOptions<FrontendConfig> frontendConfig, IOptions<FeaturesConfig> featuresConfig, ILogger<WebhookUrlRewriterService> logger)
        {
            this.webhookService = webhookService;
            this.frontendConfig = frontendConfig;
            this.featuresConfig = featuresConfig;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await UpdateWebHooksAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating webhooks during application start");
            }
        }

        /// <summary>
        /// Updates all registered webhooks to use the configured frontend base domain.
        /// This ensures webhooks point to the correct environment URL by replacing any URLs that don't match the current base domain.
        /// </summary>
        private async Task UpdateWebHooksAsync()
        {
            //Feature flag whether to do the process below
            if (!featuresConfig.Value.WebhookOverride) return;

            var baseUrl = frontendConfig.Value.BaseUrl;

            if (baseUrl == null)
            {
                logger.LogWarning("Frontend base URL is not configured. Skipping webhook updates.");
                return;
            }

            var baseDomain = baseUrl.OriginalString.TrimEnd('/');
            var allWebhooks = await webhookService.GetAllAsync(0, Int32.MaxValue);
            var webhooksToUpdate = allWebhooks.Items.Where(w => !w.Url.Contains(baseDomain)).ToList();

            if (webhooksToUpdate.Count == 0)
            {
                return;
            }

            logger.LogInformation("Updating {count} webhook(s) to use base domain: {baseDomain}", webhooksToUpdate.Count, baseDomain);

            var updateTasks = webhooksToUpdate.Select(async webhook =>
            {
                try
                {
                    var webhookUri = new Uri(webhook.Url);
                    var newUrl = baseDomain + webhookUri.AbsolutePath;

                    webhook.Url = newUrl;
                    await webhookService.UpdateAsync(webhook);

                    logger.LogInformation("Updated webhook from {oldUrl} to {newUrl}", webhookUri.AbsoluteUri, newUrl);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to update webhook with URL: {url}", webhook.Url);
                }
            });

            await Task.WhenAll(updateTasks);
            logger.LogInformation("Completed webhook domain updates.");
        }
    }
}
