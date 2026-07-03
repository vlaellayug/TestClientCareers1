using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Ph.Ats.WorkdayDirect.Config;
using Ph.Ats.WorkdayDirect.Rest;
using Ph.Ats.WorkdayDirect.Rest.Models.Validation;
using Ph.Ats.WorkdayDirect.Services;
using Ph.Ats.WorkdayDirect.Soap.Models.Common;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.Ats.WorkdayDirect.EasyApply
{
    /// <summary>
    /// Normalizes Workday application behaviour into the generic application contract.
    /// </summary>
    public sealed partial class WorkdayDirectApplicationProviderAdapter : IApplicationProviderAdapter
    {
        private readonly IWorkdayLookupService lookupService;
        private readonly IWorkdayApplicationService applicationService;
        private readonly IWorkdayRestClient workdayRestClient;
        private readonly WorkdayConfig workdayConfig;
        private readonly WorkdayApplicationFormBuilder formBuilder;
        private readonly WorkdayApplicationSubmissionMapper submissionMapper;

        public WorkdayDirectApplicationProviderAdapter(IWorkdayLookupService lookupService, IWorkdayApplicationService applicationService, IWorkdayRestClient workdayRestClient,
            IOptions<WorkdayConfig> workdayConfig, WorkdayApplicationFormBuilder formBuilder, WorkdayApplicationSubmissionMapper submissionMapper)
        {
            this.lookupService = lookupService;
            this.applicationService = applicationService;
            this.workdayRestClient = workdayRestClient;
            this.workdayConfig = workdayConfig.Value;
            this.formBuilder = formBuilder;
            this.submissionMapper = submissionMapper;
        }

        /// <inheritdoc />
        public ApplicationFormProvider Provider => ApplicationFormProvider.Workday;

        /// <inheritdoc />
        public Task<ApplicationFormResponse> GetFormAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct)
        {
            return formBuilder.BuildAsync(sourceData, content, options, ct);
        }

        /// <inheritdoc />
        public async Task<ApplicationLookupResponse> ResolveLookupAsync(string sourceKey, ApplicationLookupRequest request, string? languageCode, CancellationToken ct)
        {
            var locale = WorkdayLocaleHelper.ResolveLocale(languageCode);

            return sourceKey.ToLowerInvariant() switch
            {
                "countries" => CreateLookupResponse(sourceKey, await lookupService.GetCountryAlpha3CodesAsync(locale, ct)),
                "phonetypes" => CreateLookupResponse(sourceKey, await lookupService.GetPhoneTypesAsync(locale, ct)),
                "phonecountrycodes" => CreateLookupResponse(sourceKey, await lookupService.GetCountryPhoneCodesAsync(locale, ct)),
                "phonecodeforcountry" => CreateLookupResponse(sourceKey, await lookupService.GetCountryPhoneCodesForCountryAsync(request.Parameters.GetValueOrDefault("countryCode") ?? string.Empty, locale, ct)),
                "degreetypes" => CreateLookupResponse(sourceKey, await lookupService.GetDegreeTypesAsync(locale, ct)),
                "fieldsofstudy" => CreateLookupResponse(sourceKey, await lookupService.GetFieldOfStudyTypesAsync(locale, ct)),
                "languages" => CreateLookupResponse(sourceKey, await lookupService.GetLanguagesAsync(locale, ct)),
                "languageability" => CreateLookupResponse(sourceKey, await lookupService.GetLanguageAbilityTypeAsync(locale, ct)),
                "languageproficiency" => CreateLookupResponse(sourceKey, await lookupService.GetLanguageProficiencyAsync(locale, ct)),
                "applicantsources" => CreateLookupResponse(sourceKey, await lookupService.GetApplicantSourcesAsync(locale, ct)),
                "genders" => CreateLookupResponse(sourceKey, await lookupService.GetGenderTypesAsync(locale, ct)),
                "veteranstatuses" => CreateLookupResponse(sourceKey, await lookupService.GetVeteranStatusesAsync(locale, ct)),
                "ethnicities" => CreateLookupResponse(sourceKey, await lookupService.GetEthnicTypesAsync(request.Parameters.GetValueOrDefault("countryCode"), locale, ct)),
                "regions" => CreateLookupResponse(
                    sourceKey,
                    LocationLookUpHelper.GetSubRegionCodesForCountryCode(request.Parameters.GetValueOrDefault("countryCode") ?? string.Empty)
                        .Select(x => new KeyValuePair<string, string>(x.Key, x.Value))
                        .ToList()),
                _ => throw new NotSupportedException($"Lookup source '{sourceKey}' is not supported by the Workday adapter.")
            };
        }

        /// <inheritdoc />
        public async Task<ApplicationValidationResponse> ValidateAsync(string validatorKey, ApplicationValidationRequest request, string? languageCode, CancellationToken ct)
        {
            if (!validatorKey.Equals("validatePhoneNumber", StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException($"Validator '{validatorKey}' is not supported by the Workday adapter.");
            }

            var phoneNumber = request.Value?.Trim();
            var deviceTypeId = request.Parameters.GetValueOrDefault("phoneType");
            var countryPhoneCodeId = request.Parameters.GetValueOrDefault("phoneCode");

            if (string.IsNullOrWhiteSpace(phoneNumber) ||
                string.IsNullOrWhiteSpace(deviceTypeId) ||
                string.IsNullOrWhiteSpace(countryPhoneCodeId))
            {
                return new ApplicationValidationResponse
                {
                    ValidatorKey = validatorKey,
                    IsValid = false,
                    Message = "Phone number, phone type, and phone country code are required.",
                    Errors = new Dictionary<string, string[]>
                    {
                        ["phoneNumber"] = ["Phone number, phone type, and phone country code are required."]
                    }
                };
            }

            var endpoint = workdayConfig.Endpoints.GetRestEndpoint("person", "phoneValidation");
            var response = await workdayRestClient.PostJson<PhoneValidationResponse, PhoneValidationRequest>(
                endpoint,
                new PhoneValidationRequest
                {
                    CompletePhoneNumber = phoneNumber,
                    DeviceType = new DeviceType { Id = deviceTypeId },
                    CountryPhoneCode = new CountryPhoneCode { Id = countryPhoneCodeId }
                },
                WorkdayLocaleHelper.ResolveLocale(languageCode),
                ct);

            if (response.IsSuccessStatusCode)
            {
                return new ApplicationValidationResponse
                {
                    ValidatorKey = validatorKey,
                    IsValid = true
                };
            }

            var error = response.DeserializeError<PhoneValidationResponse>(workdayRestClient.JsonOptions);
            var message = error?.Errors.FirstOrDefault()?.ToString()
                ?? error?.Error
                ?? response.ErrorContent
                ?? response.Error
                ?? "Phone number validation failed.";

            return new ApplicationValidationResponse
            {
                ValidatorKey = validatorKey,
                IsValid = false,
                Message = message,
                Errors = new Dictionary<string, string[]>
                {
                    ["phoneNumber"] = [message]
                }
            };
        }

        /// <inheritdoc />
        public async Task<ApplicationStatusResponse> GetStatusAsync(string candidateId, string jobId, string? languageCode, CancellationToken ct)
        {
            if (!LooksLikeWorkdayWid(candidateId))
            {
                return new ApplicationStatusResponse
                {
                    CandidateId = candidateId,
                    JobId = jobId,
                    HasApplied = false,
                    Message = "Candidate id is not in a supported Workday format."
                };
            }

            var status = await applicationService.CheckIfCandidateHasAppliedForJob(candidateId, jobId, languageCode, ct);

            return new ApplicationStatusResponse
            {
                CandidateId = candidateId,
                JobId = jobId,
                HasApplied = status.HasApplied,
                ExistingCandidateId = status.HasApplied ? candidateId : null,
                Message = status.HasApplied ? "Candidate has already applied for this job." : null
            };
        }

        /// <inheritdoc />
        public async Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            try
            {
                var candidateApplication = submissionMapper.Map(request);
                var response = await applicationService.SubmitApplicationAsync(candidateApplication, WorkdayLocaleHelper.ResolveLocale(languageCode), ct);

                if (!response.Success)
                {
                    if (IsValidationFault(response))
                    {
                        var messages = BuildValidationMessages(response.Error);

                        throw new ApplicationSubmissionException(
                            ApplicationSubmissionErrorCode.InvalidRequest,
                            "The application contains invalid or unsupported values.",
                            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                            {
                                ["submission"] = messages
                            },
                            upstreamStatus: (int)response.StatusCode);
                    }

                    throw new ApplicationSubmissionException(
                        ApplicationSubmissionErrorCode.UpstreamSubmitFailed,
                        "The application could not be accepted by Workday.",
                        upstreamStatus: (int)response.StatusCode);
                }

                return new ApplicationSubmitResponse
                {
                    Success = true,
                    SubmissionId = response.Data.Candidate_Job_Application_Data.Job_Application_Reference.ID.GetValueOrWid("Job_Application_ID"),
                    CandidateId = response.Data.Candidate_Reference.ID.GetWid(),
                    Message = "Application submitted successfully.",
                    NextAction = "redirect"
                };
            }
            catch (ApplicationSubmissionException)
            {
                throw;
            }
            catch (InvalidOperationException ex)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    ex.Message,
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["submission"] = [ex.Message]
                    },
                    innerException: ex);
            }
        }

        /// <inheritdoc />
        public async Task<ApplicationRawSubmitPayloadResponse> GenerateRawPayloadAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            try
            {
                var candidateApplication = submissionMapper.Map(request);
                var xml = await applicationService.GenerateCandidateRequestXmlAsync(candidateApplication, WorkdayLocaleHelper.ResolveLocale(languageCode), ct);

                return new ApplicationRawSubmitPayloadResponse
                {
                    RawPayload = xml,
                    ContentType = "application/xml",
                    Format = "xml"
                };
            }
            catch (InvalidOperationException ex)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    ex.Message,
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["submission"] = [ex.Message]
                    },
                    innerException: ex);
            }
        }

        private static ApplicationLookupResponse CreateLookupResponse(string sourceKey, IReadOnlyCollection<KeyValuePair<string, string>> options)
        {
            return new ApplicationLookupResponse
            {
                SourceKey = sourceKey,
                Options = options
                    .Select(x => new ApplicationOptionDto
                    {
                        Value = x.Key,
                        Label = x.Value
                    })
                    .ToList()
            };
        }

        private static bool LooksLikeWorkdayWid(string value)
        {
            return value.Length == 32 && value.All(char.IsLetterOrDigit);
        }

        private static bool IsValidationFault(Soap.Models.SoapResponse<Soap.Models.Apply.PutCandidateResponse> response)
        {
            var code = response.Error?.Code;
            return !string.IsNullOrWhiteSpace(code)
                && code.Contains("validationerror", StringComparison.OrdinalIgnoreCase);
        }

        private static string[] BuildValidationMessages(Soap.Models.SoapError? error)
        {
            var messages = (error?.ValidationMessages ?? [])
                .Append(error?.Message)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(static x => SanitizeValidationMessage(x!))
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return messages.Length > 0
                ? messages
                : ["The submission contains invalid or unsupported values."];
        }

        private static string SanitizeValidationMessage(string message)
        {
            var sanitized = message.Trim();
            sanitized = sanitized.Replace("Validation error occurred.", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
            sanitized = WorkdayExceptionRegex().Replace(sanitized, string.Empty);
            sanitized = WorkdaySanitizeRegex().Replace(sanitized, " ");

            return sanitized.Trim().Trim('.');
        }

        [GeneratedRegex(@"^com\.workday\.exceptions\.[^:]+:\s*", RegexOptions.IgnoreCase)]
        private static partial Regex WorkdayExceptionRegex();

        [GeneratedRegex(@"\s+")]
        private static partial Regex WorkdaySanitizeRegex();
    }
}
