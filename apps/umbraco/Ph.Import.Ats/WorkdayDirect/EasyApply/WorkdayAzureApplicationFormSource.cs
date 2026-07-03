using System.Text.Json;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Azure.Search.Services;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Models;
using Ph.Import.Ats.EasyApply;
using Ph.Jobs.Contracts;

namespace Ph.Import.Ats.WorkdayDirect.EasyApply
{
    /// <summary>
    /// Resolves Workday application form seed data from Azure Search.
    /// </summary>
    public sealed class WorkdayAzureApplicationFormSource : AzureJobApplicationFormSourceBase
    {
        private readonly WorkdayConfig workdayConfig;

        public WorkdayAzureApplicationFormSource(IValidIdentifierService validIdentifierService, IAzureSearchService azureSearchService, IOptions<WorkdayConfig> workdayConfig)
            : base(validIdentifierService, azureSearchService)
        {
            this.workdayConfig = workdayConfig.Value;
        }

        public override ApplicationFormProvider Provider => ApplicationFormProvider.Workday;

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
                RawQuestionnairePayload = ExtractLanguageSpecificQuestionnairePayload(job.QuestionsRaw, languageCode),
                PayloadFormat = "workday.questionnaire-list.json",
                JobAttributes = new Dictionary<string, string?>
                {
                    ["applicationUrl"] = job.ApplicationUrl,
                    ["countryCode"] = job.PrimaryLocation.CountryCode
                }
            };
        }

        private string? ExtractLanguageSpecificQuestionnairePayload(string? rawPayload, string? languageCode)
        {
            if (string.IsNullOrWhiteSpace(rawPayload))
            {
                return null;
            }

            var trimmed = rawPayload.TrimStart();
            if (trimmed.StartsWith('['))
            {
                return rawPayload;
            }

            try
            {
                using var document = JsonDocument.Parse(rawPayload);
                var root = document.RootElement;

                if (root.ValueKind != JsonValueKind.Object)
                {
                    return rawPayload;
                }

                if (!string.IsNullOrWhiteSpace(languageCode) && TryGetPropertyCaseInsensitive(root, languageCode, out var specificLanguageData))
                {
                    return specificLanguageData.GetRawText();
                }

                if (TryGetPropertyCaseInsensitive(root, workdayConfig.DefaultLanguageCode, out var defaultLanguageData))
                {
                    return defaultLanguageData.GetRawText();
                }

                var firstProperty = root.EnumerateObject().FirstOrDefault();
                return firstProperty.Value.ValueKind == JsonValueKind.Undefined ? null : firstProperty.Value.GetRawText();
            }
            catch (JsonException)
            {
                return rawPayload;
            }
        }

        private static bool TryGetPropertyCaseInsensitive(JsonElement element, string propertyName, out JsonElement value)
        {
            if (element.TryGetProperty(propertyName, out value))
            {
                return true;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (property.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }

            value = default;
            return false;
        }
    }
}
