using System.Globalization;
using System.Text.Json;
using Ph.Ats.Ashby.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.Import.Ats.Ashby.EasyApply
{
    /// <summary>
    /// Direct source for Ashby application forms backed by the Ashby API.
    /// </summary>
    public sealed class AshbyDirectApplicationFormSource : IApplicationFormSource
    {
        private const string PayloadFormat = "ashby-jobform-v1";
        private readonly IAshbyFormService ashbyFormService;

        public AshbyDirectApplicationFormSource(IAshbyFormService ashbyFormService)
        {
            this.ashbyFormService = ashbyFormService;
        }

        public ApplicationFormProvider Provider => ApplicationFormProvider.Ashby;

        public async Task<ApplicationFormSourceData> GetFormSourceDataAsync(ApplicationFormSourceRequest request, CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(request.JobId);

            var response = await ashbyFormService.GetJobForm(request.JobId, ct);
            if (!response.Success || response.Model is null)
            {
                if (IsJobNotFound(response.ErrorMessage))
                {
                    throw new KeyNotFoundException($"Ashby job form '{request.JobId}' was not found.");
                }

                throw new InvalidOperationException($"Failed to fetch Ashby job form '{request.JobId}': {response.ErrorMessage ?? "no detail"}.");
            }

            var form = response.Model;
            var rawPayload = JsonSerializer.Serialize(form);
            var hasSurveys = form.SurveyFormDefinitions?.Any(s => !s.IsArchived) == true;

            return new ApplicationFormSourceData
            {
                Provider = Provider,
                SourceKind = "direct",
                LanguageCode = request.LanguageCode,
                JobId = request.JobId,
                OriginalId = form.Id,
                Reference = form.JobId ?? form.Id,
                Title = form.Title,
                LocationDisplay = form.LocationName,
                Locations = [],
                RawQuestionnairePayload = rawPayload,
                PayloadFormat = PayloadFormat,
                JobAttributes = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["hasSurveyForms"] = hasSurveys.ToString(CultureInfo.InvariantCulture)
                }
            };
        }

        private static bool IsJobNotFound(string? errorMessage)
        {
            return errorMessage?.Contains("job_board_not_found", StringComparison.OrdinalIgnoreCase) == true;
        }
    }
}
