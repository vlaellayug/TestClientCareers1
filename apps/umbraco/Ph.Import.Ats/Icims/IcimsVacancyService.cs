using Ph.Ats.Icims.Models;
using Ph.Ats.Icims.Services;
using Ph.BasePackage.Models;
using Ph.Import.Core.Models;
using Ph.Import.Core.Services;

namespace Ph.Import.Ats.Icims
{
    /// <summary>
    /// Fetches new jobs from iCIMS for the import pipeline.
    /// </summary>
    public sealed class IcimsVacancyService : IExternalDataService<IcimsJob>, IExternalDataWithSignals<IcimsJob>
    {
        private readonly IIcimsJobBoardService jobBoardService;

        public IcimsVacancyService(IIcimsJobBoardService jobBoardService)
        {
            this.jobBoardService = jobBoardService;
        }

        public async Task<DataResponse<IcimsJob>> GetAllNewContentAsync(CancellationToken cancellationToken = default)
        {
            var response = await jobBoardService.GetAllJobs(cancellationToken);

            var dataResponse = new DataResponse<IcimsJob>();

            if (response.Success && response.HasModel)
            {
                dataResponse.Data = response.Model;
            }
            else
            {
                dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, response.ErrorMessage ?? response.ErrorModel?.ToString() ?? response.StatusReason ?? "Error retrieving jobs from iCIMS"));
            }

            return dataResponse;
        }

        public async Task<DataResponse<JobChangeSignal>> GetSummariesAsync(CancellationToken cancellationToken = default)
        {
            var response = await jobBoardService.GetJobSearchResults(cancellationToken);

            var dataResponse = new DataResponse<JobChangeSignal>();

            if (response.Success && response.HasModel)
            {
                dataResponse.Data = response.Model!
                    .Select(job => new JobChangeSignal(job.Id.ToString(), job.UpdatedDate))
                    .ToList();
            }
            else
            {
                dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, response.ErrorMessage ?? response.ErrorModel?.ToString() ?? response.StatusReason ?? "Error retrieving job summaries from iCIMS"));
            }

            return dataResponse;
        }

        public async Task<DataResponse<IcimsJob>> GetDetailsAsync(IReadOnlyCollection<string> identifiers, CancellationToken cancellationToken = default)
        {
            var dataResponse = new DataResponse<IcimsJob>();

            if (identifiers is null || identifiers.Count == 0)
            {
                dataResponse.Data = [];
                return dataResponse;
            }

            var response = await jobBoardService.GetJobsByIdsAsync(identifiers, cancellationToken);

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
                    dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, $"iCIMS returned details for {actualCount} of {expectedCount} requested jobs. Aborting to prevent erroneous deletions from partial detail-fetch loss."));
                }
            }
            else
            {
                dataResponse.Alerts.Add(new AlertModel(AlertType.Danger, response.ErrorMessage ?? response.ErrorModel?.ToString() ?? response.StatusReason ?? "Error retrieving job details from iCIMS"));
            }

            return dataResponse;
        }
    }
}
