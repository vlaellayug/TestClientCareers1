using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Helpers;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Strings;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Content finder for the job template. It intercepts "generated" job URLs and assigns the <see cref="JobDetail"/> model and template to valid ones.
    /// </summary>
    /// <remarks>
    /// Docs: https://our.umbraco.com/Documentation/Reference/Routing/Request-Pipeline/IContentFinder
    /// </remarks>
    public sealed class AzureJobContentFinder : IContentFinder
    {
        private readonly IUrlGenerator<AzureJob> jobUrlGenerator;
        private readonly AppCaches appCaches;
        private readonly IJobBoardSiteService siteService;
        private readonly IShortStringHelper shortStringHelper;
        private readonly IPublishedValueFallback publishedValueFallback;
        private readonly IHttpContextAccessor httpContextAccessor;

        public AzureJobContentFinder(IUrlGenerator<AzureJob> jobUrlGenerator, AppCaches appCaches, IJobBoardSiteService siteService, IShortStringHelper shortStringHelper, IPublishedValueFallback publishedValueFallback, IHttpContextAccessor httpContextAccessor)
        {
            this.jobUrlGenerator = jobUrlGenerator ?? throw new ArgumentNullException(nameof(jobUrlGenerator));
            this.appCaches = appCaches ?? throw new ArgumentNullException(nameof(appCaches));
            this.siteService = siteService ?? throw new ArgumentNullException(nameof(siteService));
            this.shortStringHelper = shortStringHelper ?? throw new ArgumentNullException(nameof(shortStringHelper));
            this.publishedValueFallback = publishedValueFallback ?? throw new ArgumentNullException(nameof(publishedValueFallback));
            this.httpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// Tries to find content based on searching URLs under the job board for their job IDs
        /// </summary>
        /// <param name="request">The current request</param>
        /// <returns>True if the content is found; otherwise false</returns>
        public Task<bool> TryFindContent(IPublishedRequestBuilder request)
        {
            // only handle GET requests

            if (httpContextAccessor.HttpContext == null || !httpContextAccessor.HttpContext.Request.Method.Equals("GET"))
            {
                return Task.FromResult(false);
            }

            if (request.AbsolutePathDecoded.StartsWith("/servererror/"))
            {
                return Task.FromResult(false);
            }

            // if the URL segments are less than the position we expect, abort

            if (request.Uri.Segments.Length < jobUrlGenerator.IdUrlPosition)
            {
                return Task.FromResult(false);
            }

            var path = request.Uri.GetAbsolutePathDecoded();

            // is the base path a job path?

            if (!jobUrlGenerator.IsExpectedBasePath(path, request.Culture))
            {
                return Task.FromResult(false);
            }

            // let's get the job detail page

            var jobDetailPage = this.GetJobDetailPage();

            if (jobDetailPage == null)
            {
                return Task.FromResult(false);
            }

            // lets try and get the job ID from the URL segments

            if (!jobUrlGenerator.TrytGetIdentifier(request.Uri, out string identifier))
            {
                return Task.FromResult(false);
            }

            // let's check it conforms to the right characters

            if (!AzureDocumentHelper.IsValidAzureKey(identifier))
            {
                return Task.FromResult(false);
            }

            // OK, looks valid, let's continue...

            var job = new JobDetail(jobDetailPage, this.publishedValueFallback)
            {
                Identifier = identifier
            };

            request.SetPublishedContent(job);
            request.SetTemplate(new Template(shortStringHelper, "Job", "job"));

            return Task.FromResult(true);
        }

        /// <summary>
        /// Gets the job detail "holding" page node
        /// </summary>
        /// <returns>The job detail node</returns>
        private JobDetail? GetJobDetailPage()
        {
            if (Debugger.IsAttached)
            {
                return siteService.GetJobDetailPage();
            }

            return appCaches.RuntimeCache.GetUmbracoCacheItem("Ph.JobDetailPage", () => siteService.GetJobDetailPage());
        }
    }
}
