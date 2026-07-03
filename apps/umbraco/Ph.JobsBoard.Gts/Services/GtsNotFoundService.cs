using Google.Cloud.Talent.V4;
using Microsoft.Extensions.Logging;
using Ph.Examine.Searcher;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services;
using Ph.JobsBoard.Services.Abstractions;
using Ph.Modules.Services;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Used to generate related content for 404 page when using GTS
    /// </summary>
    /// <remarks>
    /// Most of the common heavy-lifting is performed in the base class
    /// </remarks>
    public sealed class GtsNotFoundService : NotFoundServiceBase
    {
        private readonly IJobSearchService<AzureJobResult> jobSearchService;
        private readonly IUrlGenerator<Job> jobUrlGenerator;
        private readonly ICacheManagementService<Job> cacheManagementService;

        public GtsNotFoundService(IJobSearchService<AzureJobResult> jobSearchService, IExamineSearcher examineSearcher, ILogger<GtsNotFoundService> logger, IUrlGenerator<Job> jobUrlGenerator, ICacheManagementService<Job> cacheManagementService, ISiteService siteService)
            : base(examineSearcher, logger, siteService)
        {
            this.jobSearchService = jobSearchService;
            this.jobUrlGenerator = jobUrlGenerator;
            this.cacheManagementService = cacheManagementService;
        }

        protected override async Task DeleteCachedContentAtUrl(string culture, string jobUrl, CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrEmpty(jobUrl))
            {
                if (Uri.TryCreate(jobUrl, UriKind.Absolute, out Uri? jobReferrerUrl))
                {
                    var path = jobReferrerUrl.GetAbsolutePathDecoded();
                    bool isJobPath = jobUrlGenerator.IsExpectedBasePath(path, culture);

                    if (isJobPath)
                    {
                        if (jobUrlGenerator.TrytGetIdentifier(jobReferrerUrl, out string identifier))
                        {
                            await cacheManagementService.DeleteCachedContentAsync(identifier, cancellationToken);
                        }
                    }
                }
            }
        }

        protected override async Task<IJobSearchResponse<AzureJobResult>> GetSearchJobsResponseAsync(JobSearchCriteria criteria, string culture, bool useForPersonalisation = false, CancellationToken cancellationToken = default)
        {
            return await this.jobSearchService.SearchJobsAsync(criteria, culture, useForPersonalisation, cancellationToken: cancellationToken);
        }
    }
}
