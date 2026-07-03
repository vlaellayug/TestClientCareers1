using Ph.Ats.SmartRecruiters.Models.Json.Posting;
using Ph.Ats.SmartRecruiters.Services;
using Ph.BasePackage.Models;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.SmartRecruiters.Posting
{
    /// <summary>
    /// Service responsible for getting new jobs from ATS (in this case SmartRecruiters Posting API).
    /// </summary>
    /// <remarks>
    /// Uses the full two-pass Posting API fetch. The Posting API only exposes a release timestamp,
    /// not a reliable last-updated timestamp, so it does not participate in the summary-skip path.
    /// </remarks>
    public sealed class SmartRecruitersVacancyService : IExternalDataService<PostingDetail>
    {
        private readonly PostingService postingService;

        public SmartRecruitersVacancyService(PostingService jobService)
        {
            postingService = jobService ?? throw new ArgumentNullException(nameof(jobService));
        }

        /// <summary>
        /// Gets the new vacancies from SmartRecruiters
        /// </summary>
        public async Task<DataResponse<PostingDetail>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            return await postingService.GetAllPostingsWithDetails(cancellationToken);
        }
    }
}
