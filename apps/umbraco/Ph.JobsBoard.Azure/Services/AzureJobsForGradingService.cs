using Azure.Search.Documents;
using Ph.Azure.Search.Services;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Used to get the Azure Jobs for the Content Grader service
    /// </summary>
    public class AzureJobsForGradingService : IJobsToGradeService
    {
        private readonly IAzureSearchService azureSearchService;

        public AzureJobsForGradingService(IAzureSearchService azureSearchService)
        {
            this.azureSearchService = azureSearchService;
        }

        /// <summary>
        /// Gets a list of Azure Jobs by Id
        /// </summary>
        /// <param name="ids">The job IDs</param>
        /// <returns>A list of Azure Job models</returns>
        public IAsyncEnumerable<AzureJob> GetJobsToGrade(IEnumerable<string> ids, CancellationToken cancellationToken = default)
        {
            var options = new GetDocumentOptions();
            options.SelectedFields.Add(nameof(AzureJob.Id));
            options.SelectedFields.Add(nameof(AzureJob.Title));
            options.SelectedFields.Add(nameof(AzureJob.Description));
            options.SelectedFields.Add(nameof(AzureJob.Urls));

            var jobs = this.azureSearchService.GetMultipleVacanciesByIdAsync<AzureJob>(ids, options, cancellationToken);

            return jobs;
        }
    }
}
