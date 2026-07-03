using Azure.Search.Documents;
using Microsoft.Extensions.Options;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Configuration;
using Ph.Jobs.Contracts;
using Ph.Modules.Services;

namespace Ph.JobsBoard.Azure.Services
{
    /// <summary>
    /// Service for getting the URL of an Azure job based on it's reference (identifier) from a querystring and then redirecting to the associated job detail page
    /// </summary>
    public class AzureJobRefRedirectService : JobRefRedirectServiceBase
    {
        private readonly IAzureSearchService azureSearchService;

        public AzureJobRefRedirectService(IOptions<JobRedirectConfig> config, IAzureSearchService azureSearchService) : base(config)
        {
            this.azureSearchService = azureSearchService;
        }

        /// <summary>
        /// If you pass in a job id (reference) and optional culture it returns the job URL from the careers site
        /// </summary>
        /// <param name="id">The job id</param>
        /// <param name="culture">The optional culture</param>
        /// <param name="field">The name of the job field in the Azure index that contains the Id being searched for. Defaults to the Id field (primary key)</param>
        /// <returns>The job URL or null if not found</returns>
        public override async Task<string?> GetUrlForJobReference(string id, string? culture = null, string field = "Id", CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(id) || cancellationToken.IsCancellationRequested)
            {
                return null;
            }

            AzureJobBase? job;

            if (string.IsNullOrEmpty(field) || field.InvariantEquals("Id"))
            {
                job = await azureSearchService.GetVacancyByIdAsync<AzureJobBase>(id, cancellationToken: cancellationToken);
            }
            else
            {
                var options = new SearchOptions()
                {
                    IncludeTotalCount = true,
                    Size = 1
                };

                options.SearchFields.Add(field);

                options.Select.Add(nameof(AzureJobBase.Id));
                options.Select.Add(nameof(AzureJobBase.Urls));

                var response = await azureSearchService.SearchAsync<AzureJobBase>($"\"{id}\"", options, cancellationToken: cancellationToken);

                if (response.TotalCount < 1)
                {
                    return null;
                }

                var result = await response.GetResultsAsync().FirstOrDefaultAsync(cancellationToken: cancellationToken);

                job = result?.Document;
            }

            if (job != null)
            {
                return job.Url(culture);
            }

            return null;
        }
    }
}
