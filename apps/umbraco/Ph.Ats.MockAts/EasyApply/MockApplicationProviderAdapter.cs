using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Abstractions.Services;

namespace Ph.Ats.MockAts.EasyApply
{
    /// <summary>
    /// Mock ATS adapter for the generic EasyApply pipeline. Has no real backend — all responses are
    /// derived deterministically from the request inputs so test runs are repeatable.
    /// </summary>
    public sealed class MockApplicationProviderAdapter : IApplicationProviderAdapter
    {
        private readonly MockApplicationFormBuilder formBuilder;
        private readonly MockApplicationSubmissionMapper submissionMapper;
        private readonly IApplicationFormSource formSource;
        private readonly IApplicationFormContentProvider contentProvider;
        private readonly ApplyConfig applyConfig;

        public MockApplicationProviderAdapter(
            MockApplicationFormBuilder formBuilder,
            MockApplicationSubmissionMapper submissionMapper,
            IEnumerable<IApplicationFormSource> formSources,
            IApplicationFormContentProvider contentProvider,
            IOptions<ApplyConfig> applyConfig)
        {
            this.formBuilder = formBuilder;
            this.submissionMapper = submissionMapper;
            this.contentProvider = contentProvider;
            this.applyConfig = applyConfig.Value;
            this.formSource = formSources.First(s => s.Provider == ApplicationFormProvider.FakeAts);
        }

        public ApplicationFormProvider Provider => ApplicationFormProvider.FakeAts;

        public Task<ApplicationFormResponse> GetFormAsync(ApplicationFormSourceData sourceData, ApplicationFormContentDto content, ApplicationFormRenderOptions options, CancellationToken ct) =>
            formBuilder.BuildAsync(sourceData, content, options, ct);

        public Task<ApplicationLookupResponse> ResolveLookupAsync(string sourceKey, ApplicationLookupRequest request, string? languageCode, CancellationToken ct)
        {
            var options = sourceKey.ToLowerInvariant() switch
            {
                "countries" => MockLookupCatalogue.GetCountries()
                    .Select(c => new ApplicationOptionDto { Value = c.Value, Label = c.Label })
                    .ToList(),
                "regions" => MockLookupCatalogue.GetRegions(request.Parameters.GetValueOrDefault("countryCode"))
                    .Select(r => new ApplicationOptionDto { Value = r.Value, Label = r.Label })
                    .ToList(),
                "schools" => MockLookupCatalogue.SearchSchools(request.SearchTerm)
                    .Select(s => new ApplicationOptionDto { Value = s.Value, Label = s.Label })
                    .ToList(),
                "screeningoptions" => ResolveScreeningOptions(request),
                _ => throw new NotSupportedException($"Lookup source '{sourceKey}' is not supported by the Mock adapter.")
            };

            return Task.FromResult(new ApplicationLookupResponse
            {
                SourceKey = sourceKey,
                Options = options
            });
        }

        public Task<ApplicationValidationResponse> ValidateAsync(string validatorKey, ApplicationValidationRequest request, string? languageCode, CancellationToken ct)
        {
            if (!string.Equals(validatorKey, "mock-answer", StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException($"Validator '{validatorKey}' is not supported by the Mock adapter.");
            }

            var isValid = !string.Equals(request.Value, "fail", StringComparison.OrdinalIgnoreCase);

            return Task.FromResult(new ApplicationValidationResponse
            {
                ValidatorKey = validatorKey,
                IsValid = isValid,
                Message = isValid ? null : "Mock validation failed because the value was 'fail'.",
                Errors = isValid
                    ? new Dictionary<string, string[]>()
                    : new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        [request.FieldId ?? "value"] = ["Enter anything except 'fail' to pass the mock validator."]
                    }
            });
        }

        public Task<ApplicationStatusResponse> GetStatusAsync(string candidateId, string jobId, string? languageCode, CancellationToken ct)
        {
            var hasApplied = HasAppliedDeterministic(candidateId, jobId);

            return Task.FromResult(new ApplicationStatusResponse
            {
                CandidateId = candidateId,
                JobId = jobId,
                HasApplied = hasApplied,
                ExistingCandidateId = hasApplied ? candidateId : null,
                Message = hasApplied ? "Candidate has already applied for this job." : null
            });
        }

        public async Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            try
            {
                // Re-build the form contract for this job and check every Required field has a value/file
                // in the request. This makes the mock adapter exercise the same 400 error path as a real ATS.
                await ValidateAgainstFormAsync(request, languageCode, ct);

                if (!string.IsNullOrWhiteSpace(request.CandidateId)
                    && HasAppliedDeterministic(request.CandidateId, request.JobId))
                {
                    throw new ApplicationSubmissionException(
                        ApplicationSubmissionErrorCode.AlreadyApplied,
                        "Sorry, your application could not be processed as our records show you have already submitted an application for this role. Thank you for your interest.");
                }

                // The dev mock-submission generator does not populate candidateId / submissionId, so synthesise
                // deterministic values from the request payload to keep the mock pipeline coherent.
                var candidateId = string.IsNullOrWhiteSpace(request.CandidateId)
                    ? "mock-cand-" + Fnv1a32Hex(BuildCandidateSeed(request))
                    : request.CandidateId;

                var submissionId = string.IsNullOrWhiteSpace(request.SubmissionId)
                    ? "mock-sub-" + Fnv1a32Hex(request.JobId + "|" + candidateId)
                    : request.SubmissionId;

                var seed = request.JobId + "|" + submissionId + "|" + candidateId;
                var applicationId = "mock-app-" + Fnv1a32Hex(seed);
                var completionHash = Sha1Short(seed);

                return new ApplicationSubmitResponse
                {
                    Success = true,
                    ApplicationId = applicationId,
                    CompletionHash = completionHash,
                    SubmissionId = submissionId,
                    CandidateId = candidateId,
                    Message = "Application submitted successfully.",
                    NextAction = "showConfirmation"
                };
            }
            catch (ApplicationSubmissionException)
            {
                throw;
            }
            catch (KeyNotFoundException ex)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    ex.Message,
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["jobId"] = [ex.Message]
                    },
                    innerException: ex);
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

        private async Task ValidateAgainstFormAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            var sourceData = await formSource.GetFormSourceDataAsync(
                new ApplicationFormSourceRequest { JobId = request.JobId, LanguageCode = languageCode },
                ct);

            var content = await contentProvider.GetContentAsync(
                new ApplicationFormContentRequest { Provider = ApplicationFormProvider.FakeAts, LanguageCode = languageCode },
                ct);

            var renderOptions = new ApplicationFormRenderOptions
            {
                SchemaVersion = applyConfig.SchemaVersion,
                FormType = applyConfig.ApplyFormType
            };

            var form = await formBuilder.BuildAsync(sourceData, content, renderOptions, ct);

            var providedValues = request.Values
                .Where(v => HasValue(v.Value))
                .Select(v => v.FieldId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var providedFiles = request.Files
                .Where(f => !string.IsNullOrWhiteSpace(f.Base64))
                .Select(f => f.FieldId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

            foreach (var section in form.Sections)
            {
                // Skip repeatable sections — required-ness for those is per-row, not per-field.
                if (section.GroupType == "repeatable")
                {
                    continue;
                }

                foreach (var field in section.Elements)
                {
                    if (!field.Required)
                    {
                        continue;
                    }

                    var satisfied = field.DataType == "file"
                        ? providedFiles.Contains(field.Id)
                        : providedValues.Contains(field.Id);

                    if (!satisfied)
                    {
                        errors[field.Id] = [$"{field.Label ?? field.Id} is required."];
                    }
                }
            }

            if (errors.Count > 0)
            {
                throw new ApplicationSubmissionException(
                    ApplicationSubmissionErrorCode.InvalidRequest,
                    "The submission is missing one or more required fields.",
                    errors);
            }
        }

        private static bool HasValue(object? value)
        {
            if (value is null) return false;
            if (value is string s) return !string.IsNullOrWhiteSpace(s);
            if (value is System.Collections.IEnumerable e and not string)
            {
                foreach (var _ in e) return true;
                return false;
            }
            return true;
        }

        public Task<ApplicationRawSubmitPayloadResponse> GenerateRawPayloadAsync(ApplicationSubmitRequest request, string? languageCode, CancellationToken ct)
        {
            var raw = MockApplicationSubmissionMapper.ToRawJson(request);

            return Task.FromResult(new ApplicationRawSubmitPayloadResponse
            {
                RawPayload = raw,
                ContentType = "application/json",
                Format = "json"
            });
        }

        private static List<ApplicationOptionDto> ResolveScreeningOptions(ApplicationLookupRequest request)
        {
            // Mock screening options are inlined on the form, so the lookup just echoes any provided
            // search term as a single synthetic option. Useful for exercising the lookup pipeline.
            var term = request.SearchTerm ?? request.Parameters.GetValueOrDefault("questionKey") ?? "yes";

            return
            [
                new ApplicationOptionDto { Value = term, Label = term }
            ];
        }

        // Builds a stable candidate seed from the submitted email / name so the same candidate gets the same
        // synthesised candidateId across submissions. Falls back to the jobId when no identifying values exist.
        private static string BuildCandidateSeed(ApplicationSubmitRequest request)
        {
            var email = FindValue(request, "emailAddress");
            if (!string.IsNullOrWhiteSpace(email))
            {
                return email.Trim().ToLowerInvariant();
            }

            var firstName = FindValue(request, "firstName");
            var lastName = FindValue(request, "lastName");
            if (!string.IsNullOrWhiteSpace(firstName) || !string.IsNullOrWhiteSpace(lastName))
            {
                return (firstName + "|" + lastName).ToLowerInvariant();
            }

            return request.JobId;
        }

        private static string? FindValue(ApplicationSubmitRequest request, string name)
        {
            var match = request.Values.FirstOrDefault(v =>
                string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(v.FieldId, name, StringComparison.OrdinalIgnoreCase));

            return match?.Value?.ToString();
        }

        // ~10% chance of "already applied" for any (candidate, job) pair, deterministic per pair.
        private static bool HasAppliedDeterministic(string? candidateId, string? jobId)
        {
            if (string.IsNullOrWhiteSpace(candidateId) || string.IsNullOrWhiteSpace(jobId))
            {
                return false;
            }

            return Fnv1a32(candidateId + "|" + jobId) % 10u == 0u;
        }

        private static uint Fnv1a32(string input)
        {
            const uint offset = 2166136261u;
            const uint prime = 16777619u;

            var hash = offset;
            var bytes = Encoding.UTF8.GetBytes(input);
            foreach (var b in bytes)
            {
                hash ^= b;
                hash *= prime;
            }
            return hash;
        }

        private static string Fnv1a32Hex(string input) => Fnv1a32(input).ToString("x8");

        private static string Sha1Short(string input)
        {
            var bytes = SHA1.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes)[..16].ToLowerInvariant();
        }
    }
}
