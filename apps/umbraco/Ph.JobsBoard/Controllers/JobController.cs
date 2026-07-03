using System.Globalization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Extensions;
using Ph.BasePackage.Services;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.BaseControllers;
using Ph.Modules.Services;
using Umbraco.Cms.Core.Web;

namespace Ph.JobsBoard.Controllers
{
    /// <summary>
    /// Render Controller that returns the job detail page
    /// </summary>
    public sealed class JobController : AsyncRenderController
    {
        private readonly ICachedJobService jobsService;
        private readonly IJobSaveService jobSaveService;
        private readonly IRecentlyViewedJobService recentlyViewedJobService;
        private readonly IJobTrackingService jobTrackingService;
        private readonly IValidIdentifierService validIdentifierService;
        private readonly ISiteService siteService;
        private readonly INotFoundService notFoundService;

        public JobController(ISiteService siteService, INotFoundService notFoundService, ICachedJobService jobsService, IJobSaveService jobSaveService, IRecentlyViewedJobService recentlyViewedJobService, 
            ILogger<JobController> logger, ICompositeViewEngine compositeViewEngine, IUmbracoContextAccessor umbracoContextAccessor,
            IJobTrackingService jobTrackingService, IValidIdentifierService validIdentifierService)
            : base(logger, compositeViewEngine, umbracoContextAccessor)
        {
            this.jobSaveService = jobSaveService ?? throw new ArgumentNullException(nameof(jobSaveService));
            this.jobTrackingService = jobTrackingService;
            this.validIdentifierService = validIdentifierService;
            this.recentlyViewedJobService = recentlyViewedJobService ?? throw new ArgumentNullException(nameof(recentlyViewedJobService));
            this.jobsService = jobsService ?? throw new ArgumentNullException(nameof(jobsService));
            this.siteService = siteService;
            this.notFoundService = notFoundService;
        }

        /// <summary>
        /// Returns the job board model with search results
        /// </summary>
        /// <returns>The job model</returns>
        public override async Task<IActionResult> IndexAsync(CancellationToken cancellationToken = default)
        {
            if (CurrentPage is not JobDetail job || !validIdentifierService.IsValidIdentifier(job.Identifier))
            {
                return NotFound();
            }

            bool probablyABot = Request.IsProbablyABot() || Request.IsMalicious();

            string culture = CultureInfo.CurrentCulture.Name;

            var cachedJob = await this.jobsService.GetJobById(job, job.Identifier, Request, culture, relatedJobs: true, cancellationToken: cancellationToken);

            if (cachedJob == null)
            {
                await this.notFoundService.DeleteCacheOnNotFoundJob(Request, culture, cancellationToken);

                if (probablyABot)
                {
                    return NotFound();
                }

                var page = siteService.Get404Page();

                if (page != null)
                {
                    await this.notFoundService.PopulateModel(page, Request, isJobDetail: true, culture, probablyABot: probablyABot, cancellationToken: cancellationToken);
                    Response.StatusCode = 404;
                    return View("~/Views/PageNotFound.cshtml", page);
                }

                return NotFound();
            }

            if (RequestUrlIsDifferentToJob(Request.GetDisplayUrl(), job.Url(culture)))
            {
                return Redirect(job.Url(culture) + Request.QueryString);
            }

            if (!probablyABot)
            {
                cancellationToken.ThrowIfCancellationRequested();

                cachedJob.IsSaved = this.jobSaveService.JobIsSaved(job.Identifier);

                Task[] jobViewTasks =
                [
                    recentlyViewedJobService.AddJobByIdAsync(cachedJob.Identifier, cancellationToken),
                    jobTrackingService.TrackJobView(job.InternalName, cancellationToken: cancellationToken)
                ];

                await Task.WhenAll(jobViewTasks);
            }

            return CurrentTemplate(cachedJob);
        }

        /// <summary>
        /// As we only need the job ID for the URL we can check what is displayed matches the real URL and redirect if not
        /// </summary>
        /// <param name="requestUrl">The incoming requested URL</param>
        /// <param name="jobUrl">The actual job URL we expect</param>
        /// <returns>True if they don't match; otherwise false</returns>
        private static bool RequestUrlIsDifferentToJob(string requestUrl, string jobUrl)
        {
            if (requestUrl.Contains("Mock")) return false;

            Uri requestUri = new(requestUrl);
            return !requestUri.LocalPath.Equals(jobUrl, StringComparison.OrdinalIgnoreCase);
        }
    }
}