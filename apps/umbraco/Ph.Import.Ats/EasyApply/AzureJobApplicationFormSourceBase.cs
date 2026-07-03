using Azure.Search.Documents;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.EasyApply
{
    /// <summary>
    /// Base source for application forms resolved from Azure Search.
    /// </summary>
    public abstract class AzureJobApplicationFormSourceBase : IApplicationFormSource
    {
        private static readonly GetDocumentOptions DocumentOptions = CreateDocumentOptions();

        private readonly IValidIdentifierService validIdentifierService;
        private readonly IAzureSearchService azureSearchService;

        protected AzureJobApplicationFormSourceBase(IValidIdentifierService validIdentifierService, IAzureSearchService azureSearchService)
        {
            this.validIdentifierService = validIdentifierService;
            this.azureSearchService = azureSearchService;
        }

        /// <inheritdoc />
        public abstract ApplicationFormProvider Provider { get; }

        /// <inheritdoc />
        public async Task<ApplicationFormSourceData> GetFormSourceDataAsync(ApplicationFormSourceRequest request, CancellationToken ct)
        {
            if (!validIdentifierService.IsValidIdentifier(request.JobId))
            {
                throw new ArgumentException("Invalid job identifier.", nameof(request.JobId));
            }

            var job = await azureSearchService.GetVacancyByIdAsync<AzureJob>(request.JobId.ToLowerInvariant(), DocumentOptions, ct);

            return job == null
                ? throw new KeyNotFoundException($"Job '{request.JobId}' was not found.")
                : BuildSourceData(job, request.LanguageCode);
        }

        protected abstract ApplicationFormSourceData BuildSourceData(AzureJob job, string? languageCode);

        protected static IReadOnlyList<ApplicationFormSourceLocationData> MapLocations(AzureJobLocation[] locations)
        {
            return locations
                .Select(location => new ApplicationFormSourceLocationData
                {
                    Identifier = location.Identifier,
                    City = location.City,
                    Region = location.Region,
                    Country = location.Country,
                    CountryCode = location.CountryCode,
                    PostalCode = location.PostalCode
                })
                .ToList();
        }

        private static GetDocumentOptions CreateDocumentOptions()
        {
            var options = new GetDocumentOptions();
            options.SelectedFields.Add(nameof(AzureJob.Id));
            options.SelectedFields.Add(nameof(AzureJob.OriginalId));
            options.SelectedFields.Add(nameof(AzureJob.Reference));
            options.SelectedFields.Add(nameof(AzureJob.Title));
            options.SelectedFields.Add(nameof(AzureJob.Locations));
            options.SelectedFields.Add(nameof(AzureJob.QuestionsRaw));
            options.SelectedFields.Add(nameof(AzureJob.ApplicationUrl));
            return options;
        }
    }
}
