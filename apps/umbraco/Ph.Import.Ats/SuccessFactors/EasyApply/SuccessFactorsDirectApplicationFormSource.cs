using System.Text.Json;
using Ph.Ats.SuccessFactors.Helpers;
using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.Import.Ats.SuccessFactors.EasyApply
{
    /// <summary>
    /// Direct source for SuccessFactors application forms backed by live requisition and screening-question data.
    /// </summary>
    public sealed class SuccessFactorsDirectApplicationFormSource : IApplicationFormSource
    {
        private const string PayloadFormat = "successfactors-application-source-v1";
        private readonly ISuccessFactorsApplicationJobService jobService;

        public SuccessFactorsDirectApplicationFormSource(ISuccessFactorsApplicationJobService jobService)
        {
            this.jobService = jobService;
        }

        public ApplicationFormProvider Provider => ApplicationFormProvider.SuccessFactors;

        public async Task<ApplicationFormSourceData> GetFormSourceDataAsync(ApplicationFormSourceRequest request, CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(request.JobId);

            var jobResponse = await jobService.GetJobDetailAsync(request.JobId, ct);
            if (!jobResponse.Success || !jobResponse.HasModel)
            {
                throw new InvalidOperationException(jobResponse.ErrorMessage ?? $"Unable to retrieve SuccessFactors job '{request.JobId}' for generic application rendering.");
            }

            var job = jobResponse.Model.Data ?? throw new KeyNotFoundException($"A SuccessFactors job with id '{request.JobId}' could not be found.");
            var screeningResponse = await jobService.GetJobScreeningQuestions(request.JobId, ct);
            var screeningQuestions = screeningResponse.Success && screeningResponse.Model?.Data?.Questions?.Results is { Count: > 0 } results
                ? results
                : [];

            var normalizedLanguage = LocaleHelper.NormaliseLocale(request.LanguageCode ?? job.DefaultLanguage);
            var payload = new SuccessFactorsApplicationSourcePayload
            {
                Job = job,
                ScreeningQuestions = screeningQuestions
            };

            return new ApplicationFormSourceData
            {
                Provider = Provider,
                SourceKind = "direct",
                LanguageCode = normalizedLanguage,
                JobId = job.JobReqId,
                OriginalId = job.JobReqId,
                Reference = string.IsNullOrWhiteSpace(job.JobCode) ? job.JobReqId : job.JobCode,
                Title = ResolveTitle(job),
                LocationDisplay = ResolveLocationDisplay(job),
                Locations = ResolveLocations(job),
                RawQuestionnairePayload = JsonSerializer.Serialize(payload),
                PayloadFormat = PayloadFormat,
                JobAttributes = BuildJobAttributes(job, screeningQuestions, normalizedLanguage)
            };
        }

        private static string ResolveTitle(JobRequisition job)
        {
            return job.JobReqLocales.Results?
                .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.JobTitle))?.JobTitle
                ?? job.Title;
        }

        private static string? ResolveLocationDisplay(JobRequisition job)
        {
            var location = job.Locations?.Results?.SelectMany(x => x.Value?.Results ?? []).FirstOrDefault();
            if (location == null)
            {
                return null;
            }

            var address = location.Address;
            var pieces = new[]
            {
                location.Name,
                address?.City,
                address?.State,
                address?.CountryCode
            };

            return string.Join(", ", pieces.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase));
        }

        private static List<ApplicationFormSourceLocationData> ResolveLocations(JobRequisition job)
        {
            var locations = job.Locations?.Results?
                .SelectMany(x => x.Value?.Results ?? [])
                .Select(location => new ApplicationFormSourceLocationData
                {
                    Identifier = location.ExternalCode,
                    City = location.Address?.City,
                    Region = location.Address?.State,
                    Country = location.Name,
                    CountryCode = location.Address?.CountryCode,
                    PostalCode = location.Address?.ZipCode
                })
                .ToList();

            return locations is { Count: > 0 } ? locations : [];
        }

        private static Dictionary<string, string?> BuildJobAttributes(JobRequisition job, IReadOnlyCollection<ScreeningQuestion> screeningQuestions, string? languageCode)
        {
            var attributes = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["defaultLanguage"] = job.DefaultLanguage,
                ["languageCode"] = languageCode,
                ["appTemplateId"] = job.AppTemplateId,
                ["templateId"] = job.TemplateId,
                ["templateName"] = job.TemplateName,
                ["templateEntityName"] = string.IsNullOrWhiteSpace(job.AppTemplateId) ? null : $"JobAppTemplate_{job.AppTemplateId}",
                ["hasScreeningQuestions"] = (screeningQuestions.Count > 0).ToString().ToLowerInvariant()
            };

            return attributes;
        }
    }
}
