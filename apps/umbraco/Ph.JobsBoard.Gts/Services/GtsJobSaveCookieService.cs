using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Services;
using Ph.Gts.Api.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Service for saving jobs for a website visitor to a cookie
    /// Works in conjunction with JavaScript in /scripts/pages/
    /// </summary>
    public sealed class GtsJobSaveCookieService : JobSaveCookieServiceBase
    {
        private readonly GtsSearchService gtsSearchService;
        private AzureJobResult[]? savedJobs;

        public GtsJobSaveCookieService(IHttpContextAccessor httpContextAccessor, GtsSearchService gtsSearchService, IVariationContextAccessor variationContextAccessor, IValidIdentifierService validIdentifierService) 
            : base(httpContextAccessor, validIdentifierService)
        {
            this.gtsSearchService = gtsSearchService ?? throw new ArgumentNullException(nameof(gtsSearchService));
        }

        /// <summary>
        /// Gets a list of the saved Job objects (removing any invalid jobs that may have been deleted) in a sexy async way
        /// </summary>
        /// <returns>A list of all saved Jobs, with the IsSaved property set</returns>
        public override async Task<AzureJobResult[]> GetSavedJobsAsync(CancellationToken cancellationToken = default)
        {
            savedJobs ??= (await gtsSearchService.GetMultipleJobsByReferenceAsync(GetSavedJobIds(), ct: cancellationToken)).ToAzureJobResults().ToArray();

            return savedJobs;
        }
    }
}