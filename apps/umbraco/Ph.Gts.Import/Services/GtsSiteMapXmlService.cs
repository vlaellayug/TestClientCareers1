using System.Xml.Linq;
using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Ph.Gts.Api.Extensions;
using Ph.Import.Core.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// Generates an XML sitemap in the root folder called sitemap.xml by combining Umbraco pages and the jobs from the Azure index
    /// </summary>
    /// <remarks>
    /// See the <see cref="SiteMapXmlServiceBase{T}"/> for where most of this work is done
    /// </remarks>
    public sealed class GtsSiteMapXmlService : SiteMapXmlServiceBase<Job>
    {
        public GtsSiteMapXmlService(IUmbracoContextFactory umbracoContextFactory, ILogger<SiteMapXmlServiceBase<Job>> logger, IWebHostEnvironment webHostEnvironment, ILocalizationService localizationService, IVariationContextAccessor variationContextAccessor)
            : base(umbracoContextFactory, logger, webHostEnvironment, localizationService, variationContextAccessor)
        {
        }

        /// <summary>
        /// Adds the GTS Jobs to the XML sitemap
        /// </summary>
        /// <param name="urlset">The URL Set to add to</param>
        /// <param name="jobs">The jobs to add</param>
        /// <param name="baseUrl">The base URL to add to</param>
        /// <returns>A count of jobs added</returns>
        protected override int AddJobsXml(XElement urlset, IEnumerable<Job>? jobs, Uri baseUrl, CancellationToken cancellationToken = default)
        {
            if (jobs == null)
            {
                return 0;
            }

            int cnt = 0;

            foreach (var job in jobs)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Get the list of URL objects for this job
                var jobUrls = job.Urls();
                if (jobUrls == null || jobUrls.Count == 0)
                {
                    continue;
                }

                // Get the single last modification date for this job
                var lastModDate = job.PostingUpdateTime.ToDateTime();

                // 2. Build a dictionary of all valid, absolute URLs for this job
                var cultureUrls = new Dictionary<string, string>(jobUrls.Count);

                foreach (var jobUrl in jobUrls)
                {
                    // We need a culture code to create the hreflang attribute
                    if (string.IsNullOrEmpty(jobUrl.Culture)) continue;

                    // Use the job's extension to get the relative URL
                    var urlValue = job.Url(jobUrl.Culture).Url;

                    if (IsValidUrl(urlValue))
                    {
                        cultureUrls[jobUrl.Culture] = new Uri(baseUrl, urlValue).ToString();
                    }
                }

                // If no valid culture URLs were found, skip this job
                if (cultureUrls.Count == 0)
                {
                    continue;
                }

                // Create a <url> entry for each culture, adding <xhtml:link> elements
                foreach (var (cultureCode, absoluteUrl) in cultureUrls)
                {
                    XElement urlNode = GetUrlElement(absoluteUrl, lastModDate);

                    // Add the xhtml:link elements for all alternates
                    foreach (var (altCultureCode, altAbsoluteUrl) in cultureUrls)
                    {
                        urlNode.Add(new XElement(xhtml + "link",
                            new XAttribute("rel", "alternate"),
                            new XAttribute("hreflang", altCultureCode),
                            new XAttribute("href", altAbsoluteUrl)
                        ), cancellationToken);
                    }

                    urlset.Add(urlNode, cancellationToken);
                    cnt++;
                }
            }

            return cnt;
        }
    }
}