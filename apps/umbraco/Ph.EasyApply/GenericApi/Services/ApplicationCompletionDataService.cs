using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Models;
using Ph.BasePackage.Services;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;
using Ph.EasyApply.Helpers;

namespace Ph.EasyApply.GenericApi.Services
{
    /// <summary>
    /// Builds and stores short-lived completion data for successful generic application submissions.
    /// </summary>
    public sealed class ApplicationCompletionDataService : IApplicationCompletionDataService
    {
        private static readonly string[] FirstNameKeys = ["firstname"];
        private static readonly string[] LastNameKeys = ["lastname"];

        private readonly Dictionary<ApplicationFormProvider, IApplicationFormSource> sources;
        private readonly FeaturesConfig featureConfig;
        private readonly IApplicationDataService applicationDataService;

        public ApplicationCompletionDataService(IEnumerable<IApplicationFormSource> sources, IOptions<FeaturesConfig> featureConfig, IApplicationDataService applicationDataService)
        {
            this.sources = sources
                .GroupBy(x => x.Provider)
                .ToDictionary(x => x.Key, x => x.Last());

            this.featureConfig = featureConfig.Value;
            this.applicationDataService = applicationDataService;
        }

        public async Task<string> StoreAsync(string applicationId, ApplicationSubmitRequest request, ApplicationSubmitResponse response, string? languageCode, CancellationToken ct)
        {
            var normalizedLanguageCode = LanguageHelper.NormalizeLanguageCode(languageCode);
            var source = GetRequiredSource();
            var sourceData = await source.GetFormSourceDataAsync(new ApplicationFormSourceRequest
            {
                JobId = request.JobId,
                LanguageCode = normalizedLanguageCode
            }, ct);

            var applyData = new ApplyData
            {
                ApplicationId = applicationId,
                JobId = request.JobId,
                JobReference = request.JobReference ?? sourceData.Reference,
                JobTitle = sourceData.Title,
                FirstName = GetValue(request, FirstNameKeys),
                LastName = GetValue(request, LastNameKeys),
                CandidateId = response.CandidateId,
                LanguageCode = normalizedLanguageCode,
                Success = response.Success,
                Message = response.Message,
                Oucome = response.NextAction,
                AdditionalData = CreateAdditionalData(response)
            };

            return applicationDataService.StoreApplicationData(applyData);
        }

        private IApplicationFormSource GetRequiredSource()
        {
            var provider = featureConfig.ApplicationFormProvider;
            if (provider == ApplicationFormProvider.None)
            {
                throw new InvalidOperationException("No application form provider has been configured.");
            }

            if (!sources.TryGetValue(provider, out var source))
            {
                throw new NotSupportedException($"No application form source has been registered for provider '{provider}'.");
            }

            return source;
        }

        private static Dictionary<string, string>? CreateAdditionalData(ApplicationSubmitResponse response)
        {
            var additionalData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(response.SubmissionId))
            {
                additionalData["submissionId"] = response.SubmissionId;
            }

            if (!string.IsNullOrWhiteSpace(response.CandidateId))
            {
                additionalData["candidateId"] = response.CandidateId;
            }

            return additionalData.Count == 0 ? null : additionalData;
        }

        private static string GetValue(ApplicationSubmitRequest request, IEnumerable<string> keys)
        {
            var match = request.Values.FirstOrDefault(x =>
                keys.Contains(NormalizeKey(x.Name)) ||
                keys.Contains(NormalizeKey(x.FieldId)));

            if (match?.Value == null)
            {
                return string.Empty;
            }

            return match.Value switch
            {
                string value => value,
                _ => match.Value.ToString() ?? string.Empty
            };
        }

        private static string NormalizeKey(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Replace("_", string.Empty, StringComparison.Ordinal).Trim().ToLowerInvariant();
        }
    }
}
