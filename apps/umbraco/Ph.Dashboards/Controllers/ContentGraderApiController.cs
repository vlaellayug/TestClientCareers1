using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.Dashboards.Models;
using Ph.Dashboards.Sections;
using Ph.Dashboards.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;
using Umbraco.Cms.Core.Hosting;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    /// <summary>
    /// API Controller for performing content analsysis on jobs
    /// </summary>
    [PluginController(VacanciesSettings.SectionName)]
    public sealed class ContentGraderApiController : UmbracoAuthorizedJsonController
    {
        private readonly ContentGraderClientService contentGraderClientService;
        private readonly IOptions<FeaturesConfig> featureConfig;
        private readonly IJobsToGradeService jobsToGradeService;
        private readonly IHostingEnvironment hostingEnvironment;

        public ContentGraderApiController(ContentGraderClientService contentGraderClientService, IOptions<FeaturesConfig> featureConfig, IJobsToGradeService jobsToGradeService, IHostingEnvironment hostingEnvironment)
        {
            this.contentGraderClientService = contentGraderClientService;
            this.featureConfig = featureConfig;
            this.jobsToGradeService = jobsToGradeService;
            this.hostingEnvironment = hostingEnvironment;
        }

        /// <summary>
        /// Gets a list of job content to analyse
        /// </summary>
        /// <returns>A set of grader request items</returns>
        /// <remarks>/Umbraco/backoffice/vacancies/JobGraderApi/GetJobsToGrade</remarks>
        [HttpPost]
        public async Task<IEnumerable<GraderRequestItem>> GetJobsToGrade([FromBody] GraderQuery query, CancellationToken cancellationToken = default)
        {
            if (!featureConfig.Value.JobGrader)
            {
                throw new HttpRequestException("The job grader is not currently available", null, System.Net.HttpStatusCode.ServiceUnavailable);
            }

            var jobs = this.jobsToGradeService.GetJobsToGrade(query.Ids.Reverse(), cancellationToken);

            return await ProcessRequests(query, jobs, cancellationToken);
        }

        /// <summary>
        /// Converts the jobs into the request objects
        /// </summary>
        /// <param name="query">The request query</param>
        /// <param name="jobs">The jobs collection</param>
        /// <returns>The requests</returns>
        private async Task<IEnumerable<GraderRequestItem>> ProcessRequests(GraderQuery query, IAsyncEnumerable<AzureJob> jobs, CancellationToken cancellationToken)
        {
            var requests = jobs.Where(j => !string.IsNullOrEmpty(j.Description)).Select(j => new GraderRequestItem()
            {
                Id = j.Id,
                Name = j.Title,
                Uri = j.UrlAbsolute(hostingEnvironment, query.Culture),
                Content = j.Description ?? string.Empty,
                GenderBias = query.GenderBias,
                Lint = query.Lint,
                Keywords = false,
                Readability = query.Readability,
                Sentiment = query.Sentiment
            });

            return await requests.ToArrayAsync(cancellationToken);
        }

        /// <summary>
        /// Grades the given content request
        /// </summary>
        /// <param name="request">The request parameters</param>
        /// <returns>The raw JSON</returns>
        /// <remarks>
        /// /Umbraco/backoffice/vacancies/JobGraderApi/GradeContent
        /// </remarks>
        [HttpPost]
        public async Task<string> GradeContent([FromBody] GraderRequestItem request, CancellationToken cancellationToken = default)
        {
            return await contentGraderClientService.GradeContent(request, cancellationToken: cancellationToken);
        }
    }
}