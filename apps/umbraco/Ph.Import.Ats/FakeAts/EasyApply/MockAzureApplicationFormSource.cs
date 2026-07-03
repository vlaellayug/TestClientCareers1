using Ph.Azure.Search.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Models;
using Ph.Import.Ats.EasyApply;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.FakeAts.EasyApply
{
    /// <summary>
    /// Resolves Mock ATS application form seed data from Azure Search.
    /// </summary>
    public sealed class MockAzureApplicationFormSource : AzureJobApplicationFormSourceBase
    {
        public MockAzureApplicationFormSource(IValidIdentifierService validIdentifierService, IAzureSearchService azureSearchService)
            : base(validIdentifierService, azureSearchService)
        {
        }

        public override ApplicationFormProvider Provider => ApplicationFormProvider.FakeAts;

        protected override ApplicationFormSourceData BuildSourceData(AzureJob job, string? languageCode)
        {
            return new ApplicationFormSourceData
            {
                Provider = Provider,
                SourceKind = "azure",
                LanguageCode = languageCode,
                JobId = job.Id,
                OriginalId = job.OriginalId,
                Reference = job.Reference,
                Title = job.Title,
                LocationDisplay = job.LocationDisplay,
                Locations = MapLocations(job.Locations),
                RawQuestionnairePayload = job.QuestionsRaw,
                PayloadFormat = "mock.screening-set.v1",
                JobAttributes = new Dictionary<string, string?>
                {
                    ["applicationUrl"] = job.ApplicationUrl,
                    ["countryCode"] = job.PrimaryLocation.CountryCode
                }
            };
        }
    }
}
