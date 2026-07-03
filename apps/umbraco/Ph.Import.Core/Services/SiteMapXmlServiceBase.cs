using System.Diagnostics;
using System.Xml.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Models;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.Import.Core.Services
{
    /// <summary>
    /// Generates an XML sitemap in the root folder called sitemap.xml
    /// </summary>
    public abstract class SiteMapXmlServiceBase<T> : ISiteMapXmlService<T> where T : class
    {
        protected static readonly XNamespace xmlns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        protected static readonly XNamespace xsi = XNamespace.Get("http://www.w3.org/2001/XMLSchema-instance");
        protected static readonly XNamespace xhtml = "http://www.w3.org/1999/xhtml";
        private static readonly SemaphoreSlim isPublishingLock = new(1, 1);

        protected readonly ILogger logger;
        protected readonly IUmbracoContextFactory umbracoContextFactory;
        protected readonly IWebHostEnvironment webHostEnvironment;
        protected readonly ILocalizationService localizationService;
        protected readonly IVariationContextAccessor variationContextAccessor;

        /// <summary>
        /// Instantiates the XML site map generator. All parameters are optional - if not passed will attempt to use current context versions.
        /// </summary>
        /// <param name="logger">The logger to use for logging</param>
        public SiteMapXmlServiceBase(IUmbracoContextFactory umbracoContextFactory, ILogger<SiteMapXmlServiceBase<T>> logger, IWebHostEnvironment webHostEnvironment, ILocalizationService localizationService, IVariationContextAccessor variationContextAccessor)
        {
            this.umbracoContextFactory = umbracoContextFactory ?? throw new ArgumentNullException(nameof(umbracoContextFactory));
            this.webHostEnvironment = webHostEnvironment ?? throw new ArgumentNullException(nameof(webHostEnvironment));
            this.localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
            this.variationContextAccessor = variationContextAccessor ?? throw new ArgumentNullException(nameof(variationContextAccessor));
            this.XmlFilePath = this.webHostEnvironment.MapPathWebRoot("/sitemap.xml");
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Gets the path to the XML file
        /// </summary>
        public string XmlFilePath { get; set; }

        /// <summary>
        /// Generates the XML Sitemap in the root of the site async
        /// </summary>
        /// <returns>The result (stats)</returns>
        public async Task<SiteMapXmlResult> GenerateSiteMapAsync(string baseUrl, IEnumerable<T>? jobs = null, CancellationToken cancellationToken = default)
        {
            // Attempt to acquire the lock immediately without waiting.
            // If it returns false, the lock is currently held by another operation.
            bool lockAcquired = await isPublishingLock.WaitAsync(TimeSpan.Zero, cancellationToken);

            if (!lockAcquired)
            {
                // The lock was not acquired immediately, meaning another operation is running.
                return new SiteMapXmlResult()
                {
                    Success = false,
                    Message = "Cannot generate Sitemap.xml as already publishing"
                };
            }

            // If we reached here, the lock was successfully acquired
            var result = new SiteMapXmlResult();

            try
            {
                var watch = new Stopwatch();
                watch.Start();

                var baseUri = new Uri(baseUrl);

                result.PagesAdded = await GenerateXmlAsync(this.XmlFilePath, baseUri, jobs, cancellationToken);

                result.TimeToGenerate = watch.Elapsed;
                result.Success = true;
                result.Message = $"{this.GetType().Name} Added {result.PagesAdded} pages in a time of {result.TimeToGenerate}";

                watch.Stop();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error generating XML Sitemap asynchronously");
                result.Success = false;
                result.Message = "Error generating XML Sitemap: " + ex.Message;
            }
            finally
            {
                isPublishingLock.Release();
            }

            // Log success/failure message after the finally block, where the result is final
            if (result.Success)
            {
                logger.LogInformation(result.Message);
            }
            else
            {
                logger.LogError(result.Message); // Log error message here too
            }


            return result;
        }

        /// <summary>
        /// Generates the XML for the sitemap
        /// </summary>
        /// <param name="xmlFilePath">The path</param>
        /// <param name="baseUrl">The base URL of all hyperlinks</param>
        /// <param name="jobs">The optional list of jobs to add alongside the Umbraco pages</param>
        /// <returns>A count</returns>
        /// <exception cref="InvalidOperationException"></exception>
        protected async Task<int> GenerateXmlAsync(string xmlFilePath, Uri baseUrl, IEnumerable<T>? jobs, CancellationToken cancellationToken = default)
        {
            int cnt = 0;

            var doc = new XDocument(new XDeclaration("1.0", "utf-8", "no"));
            var urlset = new XElement(xmlns + "urlset",
                new XAttribute("xmlns", "http://www.sitemaps.org/schemas/sitemap/0.9"),
                new XAttribute(XNamespace.Xmlns + "xsi", "http://www.w3.org/2001/XMLSchema-instance"),
                new XAttribute(XNamespace.Xmlns + "xhtml", xhtml.NamespaceName),
                new XAttribute(xsi + "schemaLocation", "http://www.sitemaps.org/schemas/sitemap/0.9        http://www.sitemaps.org/schemas/sitemap/0.9/sitemap.xsd"));

            if (File.Exists(webHostEnvironment.MapPathWebRoot("~/sitemap.xsl")))
            {
                doc.Add(new XProcessingInstruction("xml-stylesheet", "type=\"text/xsl\" href=\"sitemap.xsl\""));
            }

            using (var umbContext = this.umbracoContextFactory.EnsureUmbracoContext())
            {
                var rootNodes = GetAllContentAtRoot(umbContext);

                if (rootNodes != null && rootNodes.Length != 0)
                {
                    cnt += RecurseUmbracoNodes(urlset, rootNodes, baseUrl, umbContext.UmbracoContext, cancellationToken);
                }
                else
                {
                    throw new InvalidOperationException("No root content was found when trying to generate the XML Sitemap - this indicates a problem");
                }
            }

            cnt += AddJobsXml(urlset, jobs, baseUrl, cancellationToken);
            doc.Add(urlset);

            using (var fileStream = new FileStream(xmlFilePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true))
            {
                await doc.SaveAsync(fileStream, SaveOptions.None, cancellationToken);
            }

            return cnt;
        }

        /// <summary>
        /// This gets all the content at the root that should be in the sitemap
        /// </summary>
        /// <param name="umbContext">The umbraco context</param>
        /// <returns>The root content</returns>
        /// <remarks>
        /// As it runs in a background thread it doesn't have access to the culture, so we need to set this
        /// </remarks>
        protected IPublishedContent[] GetAllContentAtRoot(UmbracoContextReference umbContext)
        {
            var isoCode = localizationService.GetDefaultLanguageIsoCode();
            variationContextAccessor.VariationContext = new VariationContext(isoCode);
            
            return umbContext.UmbracoContext.Content?.GetAtRoot()?.Where(x => x.IsInSiteMap()).ToArray() ?? [];
        }

        // Method to recurse all nodes and create each element
        protected static int RecurseUmbracoNodes(XElement urlset, IEnumerable<IPublishedContent> nodes, Uri baseUrl, IUmbracoContext umbracoContext, CancellationToken cancellationToken)
        {
            int cnt = 0;

            foreach (IPublishedContent n in nodes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (n.IsInSiteMap() && n.IsIndexable())
                {
                    var cultures = n.Cultures;

                    if (cultures != null && cultures.Count > 1)
                    {
                        // Build a dictionary of all valid, published URLs for this node
                        // We'll use this for both the main <loc> and the <xhtml:link> alternates
                        var cultureUrls = new Dictionary<string, (string Url, DateTime Date)>();
                        foreach (var (cultureCode, cultureInfo) in cultures)
                        {
                            // Only include cultures that are actually published
                            if (n.IsPublished(cultureCode))
                            {
                                string altUrl = n.Url(cultureCode, UrlMode.Relative);
                                if (IsValidUrl(altUrl))
                                {
                                    cultureUrls[cultureCode] = (new Uri(baseUrl, altUrl).ToString(), cultureInfo.Date);
                                }
                            }
                        }

                        // Create a <url> entry for each valid culture
                        foreach (var (cultureCode, (absoluteUrl, lastModDate)) in cultureUrls)
                        {
                            // Create the basic <url> node
                            XElement urlNode = GetUrlElement(absoluteUrl, lastModDate);

                            // Add the xhtml:link elements for all alternates
                            foreach (var (altCultureCode, (altAbsoluteUrl, _)) in cultureUrls)
                            {
                                urlNode.Add(new XElement(xhtml + "link",
                                    new XAttribute("rel", "alternate"),
                                    new XAttribute("hreflang", altCultureCode),
                                    new XAttribute("href", altAbsoluteUrl)
                                ));
                            }

                            urlset.Add(urlNode);
                            cnt++;
                        }
                    }
                    else // Invariant node
                    {
                        string relativeUrl = n.Url(mode: UrlMode.Relative);
                        if (IsValidUrl(relativeUrl))
                        {
                            string url = new Uri(baseUrl, relativeUrl).ToString();
                            // Use the node's global UpdateDate for invariant content
                            XElement urlNode = GetUrlElement(url, n.UpdateDate);
                            urlset.Add(urlNode);
                            cnt++;
                        }
                    }
                }

                // Check if the node has any child nodes and, if it has, recurse them
                if (n.Children != null)
                {
                    cnt += RecurseUmbracoNodes(urlset, n.ChildrenForAllCultures ?? [], baseUrl, umbracoContext, cancellationToken);
                }
            }

            return cnt;
        }

        /// <summary>
        /// Override this to add the actual jobs
        /// </summary>
        protected abstract int AddJobsXml(XElement urlset, IEnumerable<T>? jobs, Uri baseUrl, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates an <see cref="XElement"/> node for the given published content and URL
        /// </summary>
        /// <param name="url">The absolute URL</param>
        /// <param name="lastModDate">The last modified date for this specific URL</param>
        /// <returns>An XML node for use in the sitemap</returns>
        protected static XElement GetUrlElement(string url, DateTime lastModDate) =>
            new XElement(xmlns + "url",
                new XElement(xmlns + "loc", url),
                new XElement(xmlns + "lastmod", lastModDate.ToUniversalTime())
            );

        /// <summary>
        /// Checks the URL is present and not just an empty hash
        /// </summary>
        /// <param name="url">The URL to check</param>
        /// <returns>True if valid; otherwise false</returns>
        protected static bool IsValidUrl(string url) => !string.IsNullOrEmpty(url) && url != "#";
    }
}