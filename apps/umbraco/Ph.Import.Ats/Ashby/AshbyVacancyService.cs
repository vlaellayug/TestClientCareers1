using Ph.Ats.Ashby.Models;
using Ph.Ats.Ashby.Services;
using Ph.BasePackage.Models;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.Ashby
{
    /// <summary>
    /// Service responsible for getting new jobs from Ashby ATS.
    /// </summary>
    /// <remarks>
    /// Implements both <see cref="IExternalDataService{AshbyJob}"/> (full two-pass fetch used when the
    /// summary-skip optimization is bypassed) and <see cref="IExternalDataWithSignals{AshbyJob}"/> (cheap
    /// summary pass plus targeted detail fan-out used in steady state).
    /// </remarks>
    public sealed class AshbyVacancyService : IExternalDataService<AshbyJob>, IExternalDataWithSignals<AshbyJob>
    {
        private readonly IAshbyJobBoardService ashbyJobBoardService;

        public AshbyVacancyService(IAshbyJobBoardService ashbyJobBoardService)
        {
            this.ashbyJobBoardService = ashbyJobBoardService;
        }

        public async Task<DataResponse<AshbyJob>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            var response = await this.ashbyJobBoardService.GetAllJobs(listed: true, cancellationToken: cancellationToken);

            var dataResponse = new DataResponse<AshbyJob>();

            if (response.Success && response.HasModel)
            {
                dataResponse.Data = response.Model;
            }
            else
            {
                dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, response.ErrorMessage ?? response.ErrorModel?.ToString() ?? response.StatusReason ?? "Error retrieving jobs from Ashby"));
            }

            return dataResponse;
        }

        public async Task<DataResponse<JobChangeSignal>> GetSummariesAsync(CancellationToken cancellationToken = default)
        {
            var response = await this.ashbyJobBoardService.GetJobPostingsList(listed: true, cancellationToken: cancellationToken);

            var dataResponse = new DataResponse<JobChangeSignal>();

            if (response.Success && response.HasModel)
            {
                dataResponse.Data = response.Model!
                    .Select(p => new JobChangeSignal(p.Id, ToOffsetUtc(p.UpdatedAt)))
                    .ToList();
            }
            else
            {
                dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, response.ErrorMessage ?? response.ErrorModel?.ToString() ?? response.StatusReason ?? "Error retrieving job summaries from Ashby"));
            }

            return dataResponse;
        }

        public async Task<DataResponse<AshbyJob>> GetDetailsAsync(IReadOnlyCollection<string> identifiers, CancellationToken cancellationToken = default)
        {
            var dataResponse = new DataResponse<AshbyJob>();

            if (identifiers is null || identifiers.Count == 0)
            {
                dataResponse.Data = [];
                return dataResponse;
            }

            var response = await this.ashbyJobBoardService.GetJobsByIdsAsync(identifiers, cancellationToken);

            if (response.Success && response.HasModel)
            {
                dataResponse.Data = response.Model!;

                var expectedCount = identifiers
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .Distinct(StringComparer.Ordinal)
                    .Count();

                var actualCount = response.Model!.Count(job => job is not null);

                if (actualCount < expectedCount)
                {
                    dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, $"Ashby returned details for {actualCount} of {expectedCount} requested jobs. Aborting to prevent erroneous deletions from partial detail-fetch loss."));
                }
            }
            else
            {
                dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, response.ErrorMessage ?? response.ErrorModel?.ToString() ?? response.StatusReason ?? "Error retrieving job details from Ashby"));
            }

            return dataResponse;
        }

        /// <summary>
        /// Normalises Ashby&apos;s <see cref="DateTime"/> (assumed UTC per its API docs) to a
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
