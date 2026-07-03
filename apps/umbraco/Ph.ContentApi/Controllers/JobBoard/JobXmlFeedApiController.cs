using System.Net.Mime;
using System.Xml.Linq;
using Asp.Versioning;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.BasePackage.Services;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Controllers;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.ContentApi.Controllers.JobBoard
{
    /// <summary>
    /// API Controller that generates an XML feed in various formats
    /// </summary>
    [ApiExplorerSettings(GroupName = ApiConstants.RouteGroup.JobBoard)]
    [ApiVersion(ApiConstants.Version.V1)]
    [VersionedContentApiRoute("jobxml")]
    [Produces(MediaTypeNames.Text.Xml)]
    public class JobXmlFeedApiController : ApiControllerBase
    {
        private readonly IJobXmlFeedService jobXmlFeedService;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IJobBoardSiteService siteService;
        private readonly IDefaultLanguageService defaultLanguageService;
        private readonly ILogger<JobXmlFeedApiController> logger;
        private static readonly SemaphoreSlim _xmlLock = new(1, 1);

        // this is a whitelist of "sources" that, if present in the request, are appended to the XML feed job URLs
        private static readonly HashSet<string> QueryStringWhitelist = new(StringComparer.OrdinalIgnoreCase)
        {
            "source"
        };

        private const string LinkedInFeed = "linkedin";
        private const string IndeedFeed = "indeed";
        private const string RssFeed = "rss";
        private const string RecruiticsFeed = "recruitics";

        public JobXmlFeedApiController(IHttpContextAccessor httpContextAccessor, IJobXmlFeedService jobXmlFeedService, IWebHostEnvironment webHostEnvironment,
            IJobBoardSiteService siteService, IDefaultLanguageService defaultLanguageService, ILogger<JobXmlFeedApiController> logger)
            : base(httpContextAccessor)
        {
            this.jobXmlFeedService = jobXmlFeedService ?? throw new ArgumentNullException(nameof(jobXmlFeedService));
            this.webHostEnvironment = webHostEnvironment ?? throw new ArgumentNullException(nameof(webHostEnvironment));
            this.siteService = siteService ?? throw new ArgumentNullException(nameof(siteService));
            this.defaultLanguageService = defaultLanguageService ?? throw new ArgumentNullException(nameof(defaultLanguageService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Returns the XML feed in different formats, based on the "format" query string
        /// </summary>
        /// <param name="format">The format of the XML feed (linkedin, rss, or indeed). Defaults to indeed if not specified.</param>
        /// <param name="acceptLanguage">The Accept-Language header value for culture selection.</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <remarks>
        /// By default it returns the XML in Indeed format
        /// You can append (to query string) "format=linkedin" for LinkedIn XML format or "format=rss" for RSS 2.0 format
        /// Caches the XML on disk which is then read from the controller. The cache dir is cleared when the job import runs.
        /// Also uses a short response cache which means it will be cached in Azure CDN for 1800 seconds
        /// </remarks>
        [HttpGet]
        [ResponseCache(Duration = 1800, Location = ResponseCacheLocation.Any, VaryByHeader = ApiConstants.Header.AcceptLanguage)]
        public async Task<IActionResult> GetAsync(
            [FromQuery] string? format = null,
            [FromHeader(Name = ApiConstants.Header.AcceptLanguage)] string? acceptLanguage = null,
            [FromHeader(Name = ApiConstants.Header.Refresh)] string? refreshHeader = null,
            CancellationToken cancellationToken = default)
        {
            bool refresh = IsRefreshRequested(refreshHeader);

            // Negotiate Culture
            string culture = defaultLanguageService.SetCultureOrDefault(acceptLanguage);

            // Fetch Umbraco XML page model
            var model = siteService.GetJobXmlFeedPage();
            if (model == null)
            {
                return NotFound($"Job XML Feed configuration not found for culture '{culture}'.");
            }

            if (refresh)
            {
                Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
                Response.Headers.Pragma = "no-cache";
                Response.Headers.Expires = "0";
            }

            // Process Whitelisted Query Params
            var strippedQuery = QueryString.Create(Request.Query.Where(x => QueryStringWhitelist.Contains(x.Key)));

            try
            {
                var xml = await GetXmlAndAppendSource(model, format, strippedQuery, culture, refresh, cancellationToken);
                return Content(xml, MediaTypeNames.Text.Xml);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (InvalidOperationException ex)
            {
                logger.LogWarning(ex, "Search service throttled during XML generation.");
                return StatusCode(429, "Service temporarily unavailable.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to generate {Format} feed for {Culture}", format ?? IndeedFeed, culture);
                return StatusCode(500, "Internal Server Error.");
            }
        }

        /// <summary>
        /// Gets the XML and appends any whitelisted query parameters to the job URLs
        /// </summary>
        /// <param name="model">The XML feed request</param>
        /// <param name="format">The XML feed format</param>
        /// <param name="queryString">The whitelisted querystring parameters</param>
        /// <param name="culture">The current culture</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>XML string</returns>
        private async Task<string> GetXmlAndAppendSource(JobXmlFeed model, string? format, QueryString queryString, string? culture = null, bool refresh = false, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(format))
            {
                format = IndeedFeed; // default format
            }

            format = format.ToLowerInvariant();

            var xmlFile = await GetXml(model, format, culture, refresh, cancellationToken);

            if (!queryString.HasValue)
            {
                return xmlFile;
            }

            XDocument xmlDoc = XDocument.Parse(xmlFile);

            IEnumerable<XElement?>? jobUrls = format switch
            {
                LinkedInFeed => xmlDoc.Root?.Elements("job")?.Elements("applyUrl"),
                RssFeed => xmlDoc.Root?.Element("channel")?.Elements("item")?.Elements("link"),
                _ => xmlDoc.Root?.Elements("job")?.Elements("url"),
            };

            if (jobUrls != null)
            {
                foreach (var url in jobUrls.OfType<XElement>())
                {
                    url.ReplaceNodes(FormatQueryString(url.Value, queryString));
                }
            }

            return xmlDoc.ToString();
        }

        /// <summary>
        /// Gets the XML feed, which can have been cached
        /// </summary>
        /// <param name="model">The XML request model</param>
        /// <param name="format">The XML feed format</param>
        /// <param name="culture">The current culture</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>The XML (which can be from the cache)</returns>
        private async Task<string> GetXml(JobXmlFeed model, string format, string? culture = null, bool refresh = false, CancellationToken cancellationToken = default)
        {
            string fileName = $"feed-{format}-{(culture ?? "default")}{(model.MultiLocation ? "-multiloc" : "")}.xml";
            fileName = FileHelper.ToValidFileName(fileName);

            string xmlPath = webHostEnvironment.MapPathPhDataRoot(Path.Combine(jobXmlFeedService.XmlCacheDirectory, fileName));

            // Check if file exists outside the lock, unless refresh was explicitly requested
            if (!refresh && System.IO.File.Exists(xmlPath))
            {
                return await System.IO.File.ReadAllTextAsync(xmlPath, cancellationToken);
            }

            await _xmlLock.WaitAsync(cancellationToken);
            try
            {
                // Double-check inside the lock, unless refresh was explicitly requested
                if (!refresh && System.IO.File.Exists(xmlPath))
                {
                    return await System.IO.File.ReadAllTextAsync(xmlPath, cancellationToken);
                }

                // Generate the XML
                var xmlTask = format switch
                {
                    RssFeed => jobXmlFeedService.GetRssFeedDocumentAsync(model, culture, cancellationToken),
                    LinkedInFeed => jobXmlFeedService.GetLinkedInXmlFeedAsync(model, culture, cancellationToken),
                    RecruiticsFeed => jobXmlFeedService.GetRecruiticsDocumentAsync(model, culture, cancellationToken),
                    _ => jobXmlFeedService.GetIndeedXmlFeedAsync(model, culture, cancellationToken)
                };

                var doc = await xmlTask;
                var xml = doc.Declaration != null ? doc.Declaration + Environment.NewLine + doc : doc.ToString();

                // Wtite to cache
                var cacheDir = Path.GetDirectoryName(xmlPath);
                if (!string.IsNullOrEmpty(cacheDir) && !Directory.Exists(cacheDir))
                {
                    Directory.CreateDirectory(cacheDir);
                }

                await IOHelper.WriteFileWithRetriesAsync(xmlPath, xml, cancellationToken: cancellationToken);

                return xml;
            }
            finally
            {
                _xmlLock.Release();
            }
        }

        /// <summary>
        /// Formats a URL by appending or combining a new query string.
        /// </summary>
        /// <param name="baseUrl">The base URL to format.</param>
        /// <param name="newQueryString">The query string to add or combine with the base URL.</param>
        /// <returns>An XCData object containing the formatted URL.</returns>
        /// <remarks>
        /// This method correctly handles URLs with existing query strings by merging
        /// the new query string parameters, ensuring the URL remains well-formed.
        /// </remarks>
        public static XCData FormatQueryString(string baseUrl, QueryString newQueryString)
        {
            // Attempt to create a Uri from the baseUrl.
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri? uri))
            {
                // If it's not a valid absolute URI, fall back to simple concatenation
                return new XCData(baseUrl + newQueryString.ToString());
            }

            // Use UriBuilder
            var uriBuilder = new UriBuilder(uri);

            // Get the existing query string without the leading '?'
            string existingQuery = uriBuilder.Query.TrimStart('?');

            // Get the new query string without the leading '?'
            string newQuery = newQueryString.ToString().TrimStart('?');

            if (!string.IsNullOrEmpty(existingQuery))
            {
                // If an existing query string is present, append the new parameters with '&'
                if (!string.IsNullOrEmpty(newQuery))
                {
                    uriBuilder.Query = $"{existingQuery}&{newQuery}";
                }
            }
            else
            {
                // No existing query string, just set the new one
                uriBuilder.Query = newQuery;
            }

            // Check if the port is the default for the scheme (e.g., 80 for HTTP, 443 for HTTPS)
            if ((uriBuilder.Scheme == Uri.UriSchemeHttp && uriBuilder.Port == 80) || (uriBuilder.Scheme == Uri.UriSchemeHttps && uriBuilder.Port == 443))
            {
                uriBuilder.Port = -1; // Setting port to -1 causes UriBuilder to not include it in the output string
            }

            return new XCData(uriBuilder.Uri.AbsoluteUri);
        }

        private static bool IsRefreshRequested(string? refreshHeader)
        {
            return bool.TryParse(refreshHeader, out var refresh) && refresh;
        }
    }
}
