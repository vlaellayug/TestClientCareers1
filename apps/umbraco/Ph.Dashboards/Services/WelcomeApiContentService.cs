using System.Web;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Extensions;

namespace Ph.Dashboards.Services
{
    /// <summary>
    /// Service to retrieve content from the remote Welcome API
    /// </summary>
    public sealed class WelcomeApiContentService
    {
        private readonly HttpClient client;
        private readonly IOptions<DashboardConfig> config;
        private readonly ILogger<WelcomeApiContentService> logger;

        public WelcomeApiContentService(HttpClient client, IOptions<DashboardConfig> config, ILogger<WelcomeApiContentService> logger)
        {
            this.client = client;
            this.config = config;
            this.logger = logger;
            this.client.DefaultRequestHeaders.Add("x-api-key", config.Value.ApiKey);
            this.client.AddHappydanceUserAgent();
        }

        /// <summary>
        /// Gets the Welcome API JSON content that powers the Welcome dashboard
        /// </summary>
        public async Task<string> GetWelcomeApiJson(CancellationToken cancellationToken = default)
        {
            try
            {
                var message = await client.GetStringAsync(config.Value.WelcomeApiUrl, cancellationToken);
                return HttpUtility.HtmlDecode(message);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error retieving content from Welcome API URL at {url}", config.Value.WelcomeApiUrl);
                return GetFallBackJson();
            }
        }

        private static string GetFallBackJson()
        {
            return @"{
                ""Success"": true,
                ""ErrorMessage"": ""Using fallback JSON..."",
                ""Welcome"": {
                    ""Heading"": ""Welcome to your careers site"",
                    ""WelcomeText"": ""<p>Hi, {{name}}! Welcome to your Happydance careers site.</p>\n<p>On your left you will see the <strong>Content</strong> menu that contains all the pages in your site. You can expand the tree to see more pages by left-clicking the arrow to the left of each page.</p>\n<p>The area you are looking at now is the place where you will usually edit your content once you have selected it. This area is contextual, so your options may vary depending on the type of page you are editing.</p>\n<p>You can also navigate to different sections in the top blue navigation bar or select one of the tabs below this for a sub-section. Further help can be found in the Help tab.</p>\n<p> </p>"",
                    ""Alerts"": []
                },
                ""Posts"": []
            }";
        }
    }
}
