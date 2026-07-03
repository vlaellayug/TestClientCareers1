using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.Logging;
using Ph.BasePackage.Extensions;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Content;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.BaseControllers;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.Controllers;

namespace Ph.JobsBoard.Controllers
{
    /// <summary>
    /// Controller for the job board and search
    /// </summary>
    public sealed class JobBoardController : AsyncRenderController
    {
        private readonly IJobSearchService<AzureJobResult> jobSearchService;
        private readonly IJobBoardDataService jobBoardDataService;
        private readonly IVariationContextAccessor variationContextAccessor;

        public JobBoardController(ILogger<RenderController> logger, ICompositeViewEngine compositeViewEngine, IUmbracoContextAccessor umbracoContextAccessor, IJobSearchService<AzureJobResult> jobSearchService, IJobBoardDataService jobBoardDataService, IVariationContextAccessor variationContextAccessor)
            : base(logger, compositeViewEngine, umbracoContextAccessor)
        {
            this.jobSearchService = jobSearchService ?? throw new ArgumentNullException(nameof(jobSearchService));
            this.jobBoardDataService = jobBoardDataService ?? throw new ArgumentNullException(nameof(jobBoardDataService));
            this.variationContextAccessor = variationContextAccessor ?? throw new ArgumentNullException(nameof(variationContextAccessor));
        }

        /// <summary>
        /// Returns the job board model with search results
        /// </summary>
        /// <returns>The model</returns>
        public override async Task<IActionResult> IndexAsync(CancellationToken cancellationToken = default)
        {
            var model = CurrentPage as JobBoard;

            if (model != null)
            {
                string? culture = variationContextAccessor.VariationContext?.Culture; // If you need to search with culture

                JobSearchCriteria criteria;

                bool bot = Request.IsProbablyABot(checkCookies: false) || Request.IsABadBot();

                if (bot)
                {
                    criteria = JobSearchCriteria.Empty;
                }
                else
                {
                    criteria = JobSearchCriteria.CreateFromRequest(Request.Query);
                }

                try
                {
                    model.SearchResponse = await this.jobSearchService.SearchJobsAsync(criteria, culture: culture, useCache: true, cancellationToken: cancellationToken);
                }
                // Catch cancellation first to bypass the error log, as not a "real" error
                catch (OperationCanceledException)
                {
                    // Do not log this. We rethrow so the request pipeline stops processing (no point rendering a view for a disconnected user).
                    throw;
                }
                // Catch actual errors
                catch (Exception ex)
                {
                    model.NoResultsMessage = new HtmlEncodedString("Sorry, the job search is currently unavailable at the present time. Please check back later.");
                    logger.LogError(ex, "Error performing job search in job controller: {message}", ex.Message);
                }

                // If the operation was cancelled, this code below will not execute because of the 'throw' above.
                model.LookUps = this.jobBoardDataService.GetJobSearchLookUps(criteria, culture: culture);
            }

            return CurrentTemplate(model);
        }
    }
}