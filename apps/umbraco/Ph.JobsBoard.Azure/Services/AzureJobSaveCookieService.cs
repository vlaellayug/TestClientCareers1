using Microsoft.AspNetCore.Http;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Service for saving jobs for a website visitor to a cookie
    /// Works in conjunction with JavaScript in /scripts/pages/
    /// </summary>
    public sealed class AzureJobSaveCookieService : JobSaveCookieServiceBase
    {
        private readonly IAzureSearchService azureSearchService;
        private AzureJobResult[]? savedJobs;

        public AzureJobSaveCookieService(IHttpContextAccessor httpContextAccessor, IAzureSearchService azureSearchService, IValidIdentifierService validIdentifierService) : base(httpContextAccessor, validIdentifierService)
        {
            this.azureSearchService = azureSearchService ?? throw new ArgumentNullException(nameof(azureSearchService));
        }

        /// <summary>
        /// Gets a list of the saved Job objects (removing any invalid jobs that may have been deleted) in a sexy async way
        /// </summary>
        /// <returns>A list of all saved Jobs, with the IsSaved property set</returns>
        public override async Task<AzureJobResult[]> GetSavedJobsAsync(CancellationToken cancellationToken = default)
        {
            savedJobs ??= await azureSearchService.GetMultipleVacanciesByIdAsync<AzureJobResult>(GetSavedJobIds(), cancellationToken: cancellationToken).ToArrayAsync(cancellationToken);

            return savedJobs;
        }
    }
}