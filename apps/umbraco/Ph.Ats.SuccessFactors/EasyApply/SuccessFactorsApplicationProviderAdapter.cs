using Microsoft.Extensions.Options;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.Helpers;
using Ph.Ats.SuccessFactors.Models;
using Ph.Ats.SuccessFactors.Services;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.Ats.SuccessFactors.EasyApply
{
    /// <summary>
    /// Normalizes SuccessFactors application behaviour into the generic application contract.
    /// </summary>
    public sealed class SuccessFactorsApplicationProviderAdapter : IApplicationProviderAdapter
    {
        private readonly SuccessFactorsApplicationFormBuilder formBuilder;
        private readonly SuccessFactorsApplicationSubmissionMapper submissionMapper;
        private readonly ISuccessFactorsPickListService pickListService;
        private readonly ISapApplicationService applicationService;
        private readonly SuccessFactorsExtraFieldsConfig extrasConfig;
        private readonly Dictionary<string, SuccessFactorsExtraPicklistDefinition> configuredPicklists;
        private readonly string defaultLocale;

        public SuccessFactorsApplicationProviderAdapter(
            SuccessFactorsApplicationFormBuilder formBuilder,
            SuccessFactorsApplicationSubmissionMapper submissionMapper,
            ISuccessFactorsPickListService pickListService,
            ISapApplicationService applicationService,
            IOptions<SuccessFactorsExtraFieldsConfig>? extrasOptions = null,
            IOptions<SuccessFactorsConfig>? configOptions = null)
        {
            this.formBuilder = formBuilder;
            this.submissionMapper = submissionMapper;
            this.pickListService = pickListService;
            this.applicationService = applicationService;

            this.defaultLocale = configOptions?.Value.Defaults.DefaultLocale ?? new Defaults().DefaultLocale;
            this.extrasConfig = extrasOptions?.Value ?? new SuccessFactorsExtraFieldsConfig();
            this.configuredPicklists = extrasConfig.Picklists
                .Where(p => !string.IsNullOrWhiteSpace(p.DataSourceRef))
                .GroupBy(p => p.DataSourceRef, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);
        }

        public ApplicationFormProvider Provider => ApplicationFormProvider.SuccessFactors;

        public Task<ApplicationFormResponse> GetFormAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct) =>
            formBuilder.BuildAsync(sourceData, content, options, ct);

        public async Task<ApplicationLookupResponse> ResolveLookupAsync(string sourceKey, ApplicationLookupRequest request, string? languageCode, CancellationToken ct)
        {
            var locale = LocaleHelper.NormaliseLocale(languageCode, defaultLocale);
            var options = sourceKey.ToLowerInvariant() switch
            {
                "countries" => await ResolveCountriesAsync(locale, ct),
                "salutations" => await ResolveLookupAsync("salutation", locale, ct),
                "candidatesources" => await ResolveLookupAsync("candidateSource", locale, ct),
                "educationdegrees" => await ResolveLookupAsync("degree", locale, ct),
                "educationmajors" => await ResolveLookupAsync("major", locale, ct),
                "regions" => await ResolveRegionsAsync(request.Parameters.GetValueOrDefault("countryCode"), locale, ct),
                _ => await ResolveConfiguredPicklistAsync(sourceKey, request, locale, ct)
            };

            return new ApplicationLookupResponse
            {
                SourceKey = sourceKey,
                Options = options
            };
        }

        public Task<ApplicationValidationResponse> ValidateAsync(string validatorKey, ApplicationValidationRequest request, string? languageCode, CancellationToken ct) =>
            throw new NotSupportedException("SuccessFactors server-side validators are not supported by the current generic integration.");

        public async Task<ApplicationStatusResponse> GetStatusAsync(string candidateId, string jobId, string? languageCode, CancellationToken ct)
        {
            var result = await applicationService.CheckCandidateHasAppliedAsync(candidateId, jobId, languageCode, ct);

            return new ApplicationStatusResponse
            {
                CandidateId = candidateId,
                JobId = jobId,
                HasApplied = result.HasApplied,
                ExistingCandidateId = result.CandidateId,
                Message = result.HasApplied
                    ? "Candidate has already applied for this job."
                    : null
            };
        }

        public async Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            try
            {
                var payload = submissionMapper.Map(request);
                var response = await applicationService.CreateJobApplicationAsync(payload, ct);

                if (!response.Success || response.Model?.Data == null)
                {
                    throw new ApplicationSubmissionException(
                        ApplicationSubmissionErrorCode.UpstreamSubmitFailed,
                        "The application could not be accepted by SuccessFactors.");
                }

                return new ApplicationSubmitResponse
                {
                    Success = true,
                    SubmissionId = response.Model.Data.ApplicationId,
                    CandidateId = response.Model.Data.CandidateId,
                    Message = "Application submitted successfully.",
                    NextAction = "redirect"
                };
            }
            catch (AlreadyAppliedException)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.AlreadyApplied,
                    "Sorry, your application could not be processed as our records show you have already submitted an application for this role. Thank you for your interest.");
            }
            catch (CandidateCreationException ex) when (IsDuplicateCandidateError(ex))
            {
                // SAP rejected the candidate create with "Candidate already exists" AND the
                // recovery path inside CandidateService couldn't re-find the candidate well
                // enough to proceed (usually a brief SAP indexing window where the just-
                // created candidate isn't yet visible via the find-by-email query). Surface
                // this as AlreadyApplied — semantically it's the same outcome from the
                // applicant's perspective and avoids dumping raw SAP error text on them.
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.AlreadyApplied,
                    "Sorry, your application could not be processed as our records show you have already submitted an application for this role. Thank you for your interest.");
            }
            catch (CandidateCreationException ex)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.CandidateCreationFailed,
                    ex.Message,
                    upstreamStatus: ex.UpstreamStatusCode,
                    innerException: ex);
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

        /// <summary>
        /// True when a <see cref="CandidateCreationException"/> represents SAP's
        /// "Candidate already exists" duplicate error. The message is built from SAP's
        /// JSON error model in <c>CandidateService.CreateNewCandidateAsync</c>, so we
        /// look for the canonical marker substring.
        /// </summary>
        private static bool IsDuplicateCandidateError(CandidateCreationException ex)
        {
            return !string.IsNullOrWhiteSpace(ex.Message)
                && ex.Message.Contains("Candidate already exists", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<ApplicationRawSubmitPayloadResponse> GenerateRawPayloadAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            try
            {
                var payload = submissionMapper.Map(request);
                var rawPayload = await applicationService.GenerateRawJobApplicationPayloadAsync(payload, ct);

                return new ApplicationRawSubmitPayloadResponse
                {
                    RawPayload = rawPayload,
                    ContentType = "application/json",
                    Format = "json"
                };
            }
            catch (AlreadyAppliedException)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.AlreadyApplied,
                    "Sorry, your application could not be processed as our records show you have already submitted an application for this role. Thank you for your interest.");
            }
            catch (CandidateCreationException ex)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.CandidateCreationFailed,
                    ex.Message,
                    upstreamStatus: ex.UpstreamStatusCode,
                    innerException: ex);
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

        private async Task<IReadOnlyList<ApplicationOptionDto>> ResolveCountriesAsync(string locale, CancellationToken ct)
        {
            var response = await pickListService.GetCountriesAsync(locale, ct);
            if (!response.Success || response.Model?.Data?.Results == null)
            {
                throw new InvalidOperationException(response.ErrorMessage ?? "Unable to retrieve SuccessFactors countries.");
            }

            return response.Model.Data.Results
                .Select(country => new ApplicationOptionDto
                {
                    Value = country.Iso2Code,
                    Label = country.Name
                })
                .ToList();
        }

        private async Task<IReadOnlyList<ApplicationOptionDto>> ResolveLookupAsync(string listId, string locale, CancellationToken ct)
        {
            var options = await pickListService.GetAllListOptionsLookupForLocaleAsync(listId, locale, cancellationToken: ct);
            return options.Select(static option => new ApplicationOptionDto
            {
                Value = option.Key,
                Label = option.Value
            }).ToList();
        }

        private async Task<IReadOnlyList<ApplicationOptionDto>> ResolveConfiguredPicklistAsync(string sourceKey, ApplicationLookupRequest request, string locale, CancellationToken ct)
        {
            // Tenant-configured picklists. Resolution is gated on DataSourceRef presence, so a client
            // cannot ask for an arbitrary SAP picklist id by guessing — only declared ones resolve.
            if (!configuredPicklists.TryGetValue(sourceKey, out var def))
            {
                throw new NotSupportedException($"Lookup source '{sourceKey}' is not supported by the SuccessFactors adapter.");
            }

            if (!string.IsNullOrWhiteSpace(def.ParentFieldId))
            {
                var parentValue = request.Parameters.GetValueOrDefault(def.ParentQueryParamName);
                if (string.IsNullOrWhiteSpace(parentValue))
                {
                    return [];
                }

                var parentId = parentValue.Trim();
                var parentExternalCode = await ResolveParentExternalCodeAsync(def, parentId, ct);

                var labels = await pickListService.GetPicklistLabelsAsync(
                    def.PicklistId,
                    locale,
                    parentExternalCode: parentExternalCode,
                    parentId: parentExternalCode == null ? parentId : null,
                    cancellationToken: ct);

                return labels
                    .Where(x => !string.IsNullOrWhiteSpace(x.Label) && !string.IsNullOrWhiteSpace(x.PicklistOption?.Id))
                    .OrderBy(x => x.PicklistOption?.SortOrder ?? int.MaxValue)
                    .ThenBy(x => x.Label, StringComparer.CurrentCultureIgnoreCase)
                    .Select(x => new ApplicationOptionDto
                    {
                        Value = x.PicklistOption!.Id!,
                        Label = x.Label ?? string.Empty
                    })
                    .ToList();
            }

            var options = await pickListService.GetAllListOptionsLookupForLocaleAsync(def.PicklistId, locale, cancellationToken: ct);
            return options.Select(static option => new ApplicationOptionDto
            {
                Value = option.Key,
                Label = option.Value
            }).ToList();
        }

        private async Task<string?> ResolveParentExternalCodeAsync(SuccessFactorsExtraPicklistDefinition childPicklist, string parentValue, CancellationToken ct)
        {
            if (!string.Equals(childPicklist.ParentValueSource, SuccessFactorsExtraPicklistDefinition.ParentValueSourceExternalCode, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var parentField = extrasConfig.AllFields()
                .Select(x => x.Field)
                .FirstOrDefault(x => string.Equals(x.FieldId, childPicklist.ParentFieldId, StringComparison.OrdinalIgnoreCase));

            var parentPicklist = parentField?.DataSourceRef == null
                ? null
                : extrasConfig.Picklists.FirstOrDefault(x => string.Equals(x.DataSourceRef, parentField.DataSourceRef, StringComparison.OrdinalIgnoreCase));

            if (parentPicklist == null)
            {
                return parentValue;
            }

            var parentOption = await pickListService.GetPicklistOptionByIdAsync(parentValue, ct);
            return string.IsNullOrWhiteSpace(parentOption?.ExternalCode)
                ? parentValue
                : parentOption.ExternalCode;
        }

        private async Task<IReadOnlyList<ApplicationOptionDto>> ResolveRegionsAsync(string? countryCode, string locale, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(countryCode))
            {
                return [];
            }

            var parentExternalCode = countryCode.Trim().Length == 2
                ? Ph.BasePackage.Helpers.LocationHelper.GetIso3CodeFromIso2Code(countryCode.Trim(), string.Empty)
                : countryCode.Trim();

            if (string.IsNullOrWhiteSpace(parentExternalCode))
            {
                return [];
            }

            var labels = await pickListService.GetPicklistLabelsAsync("state", locale, parentExternalCode: parentExternalCode, cancellationToken: ct);

            return labels
                .Where(x => !string.IsNullOrWhiteSpace(x.Label) && !string.IsNullOrWhiteSpace(x.PicklistOption?.Id))
                .OrderBy(x => x.PicklistOption?.SortOrder ?? int.MaxValue)
                .ThenBy(x => x.Label, StringComparer.CurrentCultureIgnoreCase)
                .Select(x => new ApplicationOptionDto
                {
                    Value = x.PicklistOption!.Id!,
                    Label = x.Label ?? string.Empty
                })
                .ToList();
        }
    }
}
