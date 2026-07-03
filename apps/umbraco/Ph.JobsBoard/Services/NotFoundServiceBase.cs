using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using Ph.BasePackage.Core;
using Ph.Examine.Searcher;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.NotFound;
using Ph.Modules.Services;

namespace Ph.JobsBoard.Services
{
    /// <summary>
    /// Base implementation of the not found service that does all the heavy lifting
    /// Azure and GTS will inherit from this to provide concrete implementation
    /// </summary>
    public abstract class NotFoundServiceBase : INotFoundService
    {
        protected readonly IExamineSearcher examineSearcher;
        protected readonly ILogger<NotFoundServiceBase> logger;
        protected readonly ISiteService siteService;
        protected static readonly char[] replaceChars = ['/', '-', '_'];

        private static readonly List<SearchField> FieldsToSearch =
        [
            new(PhConstants.Content.NodeName, 20, 0.6f),
            new(PhConstants.Content.Heading, 10, 0.5f),
            new(PhConstants.Content.Heading, 10, 0.5f, invariant: true),
            new(PhConstants.Content.MetaKeywords, 3, 0.7f),
            new(PhConstants.Content.MetaKeywords, 3, 0.7f, invariant: true),
            new(PhConstants.Content.MetaDescription, 1, 0.95f)
        ];

        protected NotFoundServiceBase(IExamineSearcher examineSearcher, ILogger<NotFoundServiceBase> logger, ISiteService siteService)
        {
            this.examineSearcher = examineSearcher;
            this.logger = logger;
            this.siteService = siteService;
        }

        /// <summary>
        /// Populates the page not found published content model
        /// </summary>
        /// <param name="pageNotFound">The page model</param>
        /// <param name="request">The current HTTP request</param>
        /// <param name="isJobDetail">A flag to indicate if this is a job detail page</param>
        /// <param name="culture">The current culture</param>
        /// <param name="probablyABot">A flag that indicates this might be a bot, when set to true</param>
        /// <returns></returns>
        public virtual async Task PopulateModel(PageNotFound pageNotFound, HttpRequest request, bool isJobDetail, string culture, bool probablyABot = false, CancellationToken cancellationToken = default)
        {
            pageNotFound.RelatedJobs = null;
            pageNotFound.Site = siteService;

            var uri = new Uri(request.GetDisplayUrl());

            if (uri != null && !probablyABot)
            {
                // This generates a search term from the URL path
                string search = string.Join(" ", uri.Segments.Skip(1).Reverse().Take(2)).ReplaceMany(replaceChars, ' ');
                search = string.Concat(search.Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c)));

                try
                {
                    pageNotFound.RelatedSearchResults = GetUmbracoSearchResults(search, culture).SearchResults.Where(x => x.Score > 0.02).Take(5);

                    if (isJobDetail)
                    {
                        pageNotFound.RelatedJobs = await GetJobSearchResults(search, culture, cancellationToken);
                    }
                }
                // Catch cancellation first to bypass the error log, as not a "real" error
                catch (OperationCanceledException)
                {
                    // Do not log this. We rethrow so the request pipeline stops processing (no point rendering a view for a disconnected user).
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error running search in 404 page for searchterm {term}", search);
                }
            }
        }

        /// <summary>
        /// Checks if the URL or referrer URL for the item not found is a job page. If it is, then will attempt to delete the cached job.
        /// This helps ensure if a related job is not found then the related jobs are regenerated and cache rehydrated.
        /// </summary>
        /// <param name="request">The HTTP request</param>
        /// <param name="culture">The current culture</param>
        public virtual async Task DeleteCacheOnNotFoundJob(HttpRequest request, string culture, CancellationToken cancellationToken = default)
        {
            var jobUrl = request.GetDisplayUrl();
            await DeleteCachedContentAtUrl(culture, jobUrl, cancellationToken);

            var referrerUrl = request.Headers.Referer;

            if (!StringValues.IsNullOrEmpty(referrerUrl))
            {
                await DeleteCachedContentAtUrl(culture, referrerUrl.ToString(), cancellationToken);
            }
        }

        /// <summary>
        /// Implement to perform the deleteion of cached content for the given URL and culture
        /// </summary>
        /// <param name="culture">The culture</param>
        /// <param name="jobUrl">The job URL</param>
        protected abstract Task DeleteCachedContentAtUrl(string culture, string jobUrl, CancellationToken cancellationToken = default);

        /// <summary>
        /// This performs a job search so we can show suggested jobs on the 404 page. It does nothing if throttled.
        /// </summary>
        /// <param name="searchTerm">The search term derived from the URL</param>
        /// <param name="culture">The culture</param>
        /// <returns>A list of jobs</returns>
        protected virtual async Task<IEnumerable<AzureJobResult>> GetJobSearchResults(string searchTerm, string culture, CancellationToken cancellationToken = default)
        {
            var criteria = new JobSearchCriteria()
            {
                SearchTerm = searchTerm,
                PageSize = 5
            };

            var response = await GetSearchJobsResponseAsync(criteria, culture, useForPersonalisation: false, cancellationToken: cancellationToken);

            if (response.HasResults)
            {
                var results = response.PagedResults.CurrentItems;
                return results ?? [];
            }

            return [];
        }

        /// <summary>
        /// Implement to perform a search of jobs based on the criteria
        /// </summary>
        /// <param name="criteria">The search criteria</param>
        /// <param name="culture">The culture</param>
        /// <param name="useForPersonalisation">Whether to use for personalisation</param>
        /// <returns></returns>
        protected abstract Task<IJobSearchResponse<AzureJobResult>> GetSearchJobsResponseAsync(JobSearchCriteria criteria, string culture, bool useForPersonalisation = false, CancellationToken cancellationToken = default);

        /// <summary>
        /// This performs an Umbraco content (Examine) search so we can show suggested pages on the 404 page.
        /// </summary>
        /// <param name="searchTerm">The search term derived from the URL</param>
        /// <param name="culture">The culture</param>
        /// <returns>Examine results</returns>
        private ExamineSearchResults GetUmbracoSearchResults(string searchTerm, string culture)
        {
            return examineSearcher.Search(searchTerm, FieldsToSearch, PhConstants.Search.ExternalIndex, culture);
        }
    }
}
