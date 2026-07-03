using Ph.Ats.SmartRecruiters.Models.Json.JobsApi;
using Ph.Ats.SmartRecruiters.Services;
using Ph.BasePackage.Models;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.SmartRecruiters.JobsApi
{
    /// <summary>
    /// Service responsible for getting new jobs from ATS (in this case SmartRecruiters JobsApi Service).
    /// </summary>
    /// <remarks>
    /// Implements both <see cref="IExternalDataService{JobDetail}"/> (full two-pass fetch used when the
    /// summary-skip optimization is bypassed) and <see cref="IExternalDataWithSignals{JobDetail}"/> (cheap
    /// summary pass plus targeted detail fan-out used in steady state). The SmartRecruiters Jobs API
    /// exposes <c>updatedOn</c> on the partial job summary list so the diff loop can skip detail fetches
    /// for jobs whose source timestamp matches the persisted <c>SourceUpdatedAt</c>.
    /// </remarks>
    public sealed class SmartRecruitersVacancyService : IExternalDataService<JobDetail>, IExternalDataWithSignals<JobDetail>
    {
        private readonly JobsService jobService;

        public SmartRecruitersVacancyService(JobsService jobService)
        {
            this.jobService = jobService ?? throw new ArgumentNullException(nameof(jobService));
        }

        /// <summary>
        /// Gets the new vacancies from SmartRecruiters
        /// </summary>
        public async Task<DataResponse<JobDetail>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            return await jobService.GetAllJobsWithDetailsAsync(cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Projects the cheap partial-job list from the Jobs API to a set of <see cref="JobChangeSignal"/>
        /// values. The summary list already prunes ignored statuses (<c>CANCELLED</c>, <c>ON_HOLD</c>)
        /// inside <see cref="JobsService.GetAllJobsList"/>, matching the detail-side filtering, so the
        /// summary and detail passes stay in sync — without that the diff loop would treat
        /// summary-only / detail-only jobs as deletions.
        /// </summary>
        public async Task<DataResponse<JobChangeSignal>> GetSummariesAsync(CancellationToken cancellationToken = default)
        {
            var dataResponse = new DataResponse<JobChangeSignal>();

            try
            {
                var partials = await jobService.GetAllJobsList();

                dataResponse.Data = partials
                    .Where(p => !string.IsNullOrWhiteSpace(p.Id))
                    .Select(p => new JobChangeSignal(p.Id, ToOffsetUtc(p.UpdatedOn)))
                    .ToList();
            }
            catch (Exception ex)
            {
                dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, $"Error retrieving job summaries from SmartRecruiters: {ex.Message}"));
            }

            return dataResponse;
        }

        public async Task<DataResponse<JobDetail>> GetDetailsAsync(IReadOnlyCollection<string> identifiers, CancellationToken cancellationToken = default)
        {
            var dataResponse = new DataResponse<JobDetail>();

            if (identifiers is null || identifiers.Count == 0)
            {
                dataResponse.Data = [];
                return dataResponse;
            }

            var response = await jobService.GetJobsByIdsAsync(identifiers, cancellationToken: cancellationToken);

            if (response.HasData)
            {
                dataResponse.Data = response.Data;
            }
            else
            {
                dataResponse.Data = [];
            }

            // Propagate any alerts (e.g. Danger if the underlying batch reported an API failure) — keeps
            // the abort-on-detail-failure guard inside the pipeline aware of partial failures.
            foreach (var alert in response.Alerts)
            {
                dataResponse.Alerts.Add(alert);
            }

            var expectedCount = identifiers
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .Count();

            var actualCount = dataResponse.Data?.Count(job => job is not null) ?? 0;

            if (actualCount < expectedCount)
            {
                dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, $"SmartRecruiters returned details for {actualCount} of {expectedCount} requested jobs. Aborting to prevent erroneous deletions from partial detail-fetch loss."));
            }

            return dataResponse;
        }

        /// <summary>
        /// Normalises SmartRecruiters' <see cref="DateTime"/> (documented UTC) to a
        /// <see cref="DateTimeOffset"/> so it can be compared against the value persisted on
        /// <c>AzureJob.SourceUpdatedAt</c>. Returns <c>null</c> for unset/zero values so a
        /// missing source timestamp falls through to "fetch detail".
        /// </summary>
        private static DateTimeOffset? ToOffsetUtc(DateTime value)
        {
            if (value == default)
            {
                return null;
            }

            return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc), TimeSpan.Zero);
        }
    }
}
