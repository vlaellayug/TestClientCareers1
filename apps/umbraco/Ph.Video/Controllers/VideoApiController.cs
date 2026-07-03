using System.Net;
using Ph.Video.Models;
using Ph.Video.Services;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Video.Controllers
{
    [PluginController("PhVideo")]
    public sealed class VideoApiController : UmbracoAuthorizedJsonController
    {
        private readonly IVideoParserService videoParserService;
        private readonly IHttpClientFactory clientFactory;

        public VideoApiController(IVideoParserService videoParserService, IHttpClientFactory clientFactory)
        {
            this.videoParserService = videoParserService;
            this.clientFactory = clientFactory;
        }

        /// <summary>
        /// API endpoint to get video information from a video URL
        /// </summary>
        /// <param name="url">The video URL</param>
        /// <returns>Info on the video or null if none found</returns>
        /// <remarks>
        /// See /Umbraco/backoffice/PhVideo/VideoApi/GetVideoFromUrl?url=https://www.youtube.com/watch?v=dQw4w9WgXcQ
        /// </remarks>
        public VideoResult? GetVideoFromUrl(string url)
        {
            return this.videoParserService.GetVideoDetails(url);
        }

        /// <summary>
        /// Simple check to see whether a URL exists (returns a valid status code)
        /// </summary>
        /// <param name="url">The URL to check</param>
        /// <returns>True if exists; otherwise false</returns>
        public async Task<bool> UrlExists(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out _))
            {
                return false;
            }

            var client = clientFactory.CreateClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/107.0.0.0 Safari/537.36");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/webp,*/*;q=0.8");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Connection", "keep-alive");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Encoding", "gzip, deflate, br");

            client.Timeout = TimeSpan.FromSeconds(10);

            try
            {
                // Create and send a HEAD request with minimal response reading
                var headRequest = new HttpRequestMessage(HttpMethod.Head, url);
                var headResponse = await client.SendAsync(headRequest, HttpCompletionOption.ResponseHeadersRead);

                if (headResponse.IsSuccessStatusCode)
                {
                    return true;
                }

                // If the server doesn't support HEAD, it might return 405 Method Not Allowed
                if (headResponse.StatusCode == HttpStatusCode.MethodNotAllowed)
                {
                    // Fallback to GET, again only reading headers
                    var getResponse = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
                    return getResponse.IsSuccessStatusCode;
                }

                return false;
            }
            catch (HttpRequestException)
            {
                return false;
            }
            catch (TaskCanceledException)
            {
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
