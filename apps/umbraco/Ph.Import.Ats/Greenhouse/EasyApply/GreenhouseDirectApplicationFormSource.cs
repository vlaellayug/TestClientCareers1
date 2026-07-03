using Ph.Ats.Greenhouse.Models;
using Ph.Ats.Greenhouse.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.Import.Ats.Greenhouse.EasyApply
{
    /// <summary>
    /// Direct source for Greenhouse application forms backed by the Job Board API.
    /// </summary>
    public sealed class GreenhouseDirectApplicationFormSource : IApplicationFormSource
    {
        private const string PayloadFormat = "greenhouse-job-board-job-v1";
        private readonly IGreenhouseJobBoardService greenhouseJobBoardService;

        public GreenhouseDirectApplicationFormSource(IGreenhouseJobBoardService greenhouseJobBoardService)
        {
            this.greenhouseJobBoardService = greenhouseJobBoardService;
        }

        public ApplicationFormProvider Provider => ApplicationFormProvider.Greenhouse;

        public async Task<ApplicationFormSourceData> GetFormSourceDataAsync(ApplicationFormSourceRequest request, CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(request.JobId);

            var response = await greenhouseJobBoardService.GetJobDetail(
                request.JobId,
                includeQuestions: true,
                includeJson: true,
                cancellationToken: ct);

            if (!response.Success || !response.HasModel)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    throw new KeyNotFoundException($"A Greenhouse job with id '{request.JobId}' could not be found.");
                }

                throw new InvalidOperationException(
                    response.ErrorMessage ?? $"Unable to retrieve Greenhouse job '{request.JobId}' for generic application rendering.");
            }

            var job = response.Model;
            var locationDisplay = string.IsNullOrWhiteSpace(job.Location?.Name) ? null : job.LocationFormatted();
            var rawPayload = string.IsNullOrWhiteSpace(response.Json)
                ? System.Text.Json.JsonSerializer.Serialize(job)
                : response.Json;

            return new ApplicationFormSourceData
            {
                Provider = Provider,
                SourceKind = "direct",
                LanguageCode = request.LanguageCode,
                JobId = job.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                OriginalId = job.InternalJobId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? request.JobId,
                Reference = string.IsNullOrWhiteSpace(job.RequisitionId)
                    ? job.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : job.RequisitionId,
                Title = job.Title,
                LocationDisplay = locationDisplay,
                Locations = CreateLocations(job),
                RawQuestionnairePayload = rawPayload,
                PayloadFormat = PayloadFormat,
                JobAttributes = CreateJobAttributes(job)
            };
        }

        private static IReadOnlyList<ApplicationFormSourceLocationData> CreateLocations(GreenhouseJob job)
        {
            if (string.IsNullOrWhiteSpace(job.Location?.Name))
            {
                return [];
            }

            return
            [
                new ApplicationFormSourceLocationData
                {
                    Identifier = job.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Country = job.Location.Name
                }
            ];
        }

        private static Dictionary<string, string?> CreateJobAttributes(GreenhouseJob job)
        {
            return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["educationRequired"] = IsRequiredFlag(job.Education).ToString().ToLowerInvariant(),
                ["employmentRequired"] = IsRequiredFlag(job.Employment).ToString().ToLowerInvariant(),
                ["hasDemographicQuestions"] = (job.DemographicQuestions?.Questions.Count > 0).ToString().ToLowerInvariant(),
                ["hasComplianceQuestions"] = (job.Compliance?.Count > 0).ToString().ToLowerInvariant(),
                ["hasDataCompliance"] = (job.DataCompliance?.Count > 0).ToString().ToLowerInvariant()
            };
        }

        private static bool IsRequiredFlag(string? value)
        {
            return value?.Equals("education_required", StringComparison.OrdinalIgnoreCase) == true
                || value?.Equals("employment_required", StringComparison.OrdinalIgnoreCase) == true;
        }
    }
}
