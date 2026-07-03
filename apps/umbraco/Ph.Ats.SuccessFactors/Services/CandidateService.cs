using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Ph.Ats.SuccessFactors.Config;
using Ph.Ats.SuccessFactors.HttpRest;
using Ph.Ats.SuccessFactors.Models;
using Ph.Rest;
using Ph.SignalR.Hubs;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Used to fetch and create candidates in SucessFactors
    /// </summary>
    /// <remarks>
    /// See https://help.sap.com/docs/successfactors-platform/sap-successfactors-api-reference-guide-odata-v2/candidate-and-candidatebackground?locale=en-US
    /// </remarks>
    public class CandidateService : SapRestServiceBase, ISapCandidateService
    {
        private const string CandidateTaggingPermissionError = "Recruiting Candidate Tagging permission in Admin Center is not enabled";
        private const string CandidateAlreadyExistsError = "Candidate already exists";

        public CandidateService(SuccessFactorsRestClient restClient, IOptions<SuccessFactorsConfig> config, IImportHubClientService hubClientService, ILogger<CandidateService> logger)
            : base(restClient, config, hubClientService, logger)
        {
        }

        public const string CandidateEndpoint = "CandidateLight"; // used for reads/searches
        public const string CandidateCreateEndpoint = "Candidate";

        /// <summary>
        /// Gets a single candidate by ID, with basic fields only.
        /// </summary>
        public async Task<CandidateBasic?> GetCandidateBasicByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            var query = new Dictionary<string, StringValues>
            {
                ["$select"] = CandidateSelect.Basic
            };

            return await GetByKeyAsync<CandidateBasic>(CandidateEndpoint, id, query, cancellationToken);
        }

        /// <summary>
        /// Creates a new candidate record in SuccessFactors using the richer <c>Candidate</c> endpoint.
        /// This method performs the raw POST only and does not attempt any matching or duplicate detection.
        /// </summary>
        /// <param name="candidate">The candidate payload to create in SuccessFactors.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The raw SuccessFactors create response.</returns>
        public virtual async Task<ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse>> CreateCandidateAsync(CandidateCreate candidate, CancellationToken cancellationToken = default)
        {

            // 2. Debug Inspection Block
#if DEBUG
            // You can set a breakpoint on 'debugJson' to inspect the exact payload to create new candidate
            string debugJson = JsonSerializer.Serialize(candidate, debugJsonOptions);

            // Log it so you can see it in the Output window/Console
            Console.WriteLine("Creating candidate...");
            Console.WriteLine(debugJson);
#endif

            var response = await restClient.Post<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse>(CandidateCreateEndpoint, candidate, cancellationToken: cancellationToken);
            return response;
        }

        /// <summary>
        /// Resolves whether the current applicant should reuse an existing SuccessFactors candidate or create a new one.
        /// This is the main confidence-based orchestration method and returns both the resolved candidate and the
        /// internal scoring metadata used for reuse and duplicate-application decisions.
        /// </summary>
        /// <param name="candidate">The candidate details derived from the incoming application request.</param>
        /// <param name="candidateId">An optional existing candidate ID supplied by the client.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>
        /// A <see cref="CandidateResolutionResult"/> containing the resolved candidate record, whether an existing
        /// candidate was reused, the normalized confidence score, and whether the match is strong enough to support
        /// duplicate-application checks.
        /// </returns>
        public async Task<CandidateResolutionResult> ResolveCandidateAsync(CandidateCreate candidate, string? candidateId, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(candidate);

            var findReq = BuildFindRequest(candidate, candidateId);

            var match = await ResolveCandidateMatchAsync(findReq, cancellationToken);

            if (match?.Candidate != null &&
                !match.IsDisqualified &&
                !match.IsAmbiguous &&
                match.ConfidenceScore >= CandidateMatchRules.ReuseThreshold)
            {
                logger.LogDebug("SAP: Reusing existing candidate {CandidateId} for email {Email} with confidence {Confidence}", match.Candidate.CandidateId, candidate.ContactEmail, match.ConfidenceScore);

                return new CandidateResolutionResult
                {
                    Candidate = MapExistingCandidate(match.Candidate),
                    ReusedExistingCandidate = true,
                    ConfidenceScore = match.ConfidenceScore,
                    EligibleForDuplicateCheck = match.ConfidenceScore >= CandidateMatchRules.DuplicateThreshold,
                    MatchResult = match
                };
            }

            try
            {
                var createdCandidate = await CreateNewCandidateAsync(candidate, cancellationToken);

                return new CandidateResolutionResult
                {
                    Candidate = createdCandidate,
                    ReusedExistingCandidate = false,
                    ConfidenceScore = match?.ConfidenceScore ?? 0,
                    EligibleForDuplicateCheck = false,
                    MatchResult = match
                };
            }
            catch (CandidateCreationException ex) when (ShouldRetryResolveExistingCandidate(ex))
            {
                logger.LogWarning(ex, "SAP: Candidate create reported an existing candidate for {Email}. Re-running candidate match before failing.", candidate.ContactEmail);

                var duplicateMatch = await ResolveCandidateMatchAsync(BuildFindRequest(candidate, null), cancellationToken);

                if (duplicateMatch is { Candidate: { } recoveredCandidate } && CanRecoverFromDuplicateCandidateCreate(duplicateMatch))
                {
                    logger.LogInformation("SAP: Recovered from duplicate candidate create by reusing existing candidate {CandidateId} for {Email} with confidence {Confidence}.",
                        recoveredCandidate.CandidateId,
                        candidate.ContactEmail,
                        duplicateMatch.ConfidenceScore);

                    // SAP itself just told us this candidate already exists (the create POST
                    // failed with "Candidate already exists"), and our re-find confirmed the
                    // identity at or above the reuse threshold. That's a stronger signal than
                    // the local confidence score alone, so unconditionally enable the
                    // duplicate-application check downstream — otherwise the same person can
                    // resubmit indefinitely and we'd surface a noisy upstream JobApplication
                    // error instead of a clean "you've already applied" message.
                    return new CandidateResolutionResult
                    {
                        Candidate = MapExistingCandidate(recoveredCandidate),
                        ReusedExistingCandidate = true,
                        ConfidenceScore = duplicateMatch.ConfidenceScore,
                        EligibleForDuplicateCheck = true,
                        MatchResult = duplicateMatch
                    };
                }

                throw;
            }
        }

        /// <summary>
        /// Compatibility wrapper that resolves the candidate using the internal confidence model and returns only the
        /// final candidate record. Use <see cref="ResolveCandidateAsync(CandidateCreate, string?, CancellationToken)"/>
        /// when callers also need the confidence details.
        /// </summary>
        /// <param name="candidate">The candidate details derived from the incoming application request.</param>
        /// <param name="candidateId">An optional existing candidate ID supplied by the client.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The resolved candidate record, either reused or newly created.</returns>
        public async Task<CandidateCreateResult?> FindOrCreateCandidateAsync(CandidateCreate candidate, string? candidateId, CancellationToken cancellationToken = default)
        {
            var result = await ResolveCandidateAsync(candidate, candidateId, cancellationToken);
            return result.Candidate;
        }

        /// <summary>
        /// Finds candidate(s) by email, then optionally firms up match using id/name/country/phone.
        /// strict = true => require the higher duplicate-check threshold.
        /// strict = false => require the reuse threshold.
        /// </summary>
        /// <param name="req">The candidate identity details to match against existing same-email records.</param>
        /// <param name="strict">
        /// When <c>true</c>, only returns a match if confidence is high enough for duplicate-application decisions.
        /// When <c>false</c>, uses the lower reuse threshold.
        /// </param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>
        /// The best matching candidate when confidence is high enough and the result is not ambiguous; otherwise <c>null</c>.
        /// </returns>
        public virtual async Task<CandidateWithAddress?> FindCandidateAsync(CandidateFindRequest req, bool strict = false, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(req);

            if (string.IsNullOrWhiteSpace(req.Email))
                throw new ArgumentException("SAP: Email is required when searching for a candidate.", nameof(req));

            var match = await ResolveCandidateMatchAsync(req, cancellationToken);
            if (match?.Candidate == null || match.IsDisqualified || match.IsAmbiguous)
                return null;

            var threshold = strict ? CandidateMatchRules.DuplicateThreshold : CandidateMatchRules.ReuseThreshold;
            return match.ConfidenceScore >= threshold ? match.Candidate : null;
        }

        protected virtual async Task<CandidateMatchResult?> ResolveCandidateMatchAsync(CandidateFindRequest req, CancellationToken cancellationToken = default)
        {
            var emailLower = req.Email.Trim().ToLowerInvariant();
            var candidates = await GetCandidatesByEmailAsync(emailLower, cancellationToken);
            return CandidateMatchEvaluator.SelectBestMatch(candidates, req);
        }

        /// <summary>
        /// Finds candidates based on email address
        /// </summary>
        /// <param name="emailLower">The lower-case email address</param>
        /// <returns>A list of matches up to 200 max</returns>
        protected virtual Task<List<CandidateWithAddress>> GetCandidatesByEmailAsync(string emailLower, CancellationToken cancellationToken = default)
        {
            var filter = BuildCandidateEmailFilter(emailLower);

            var query = new Dictionary<string, StringValues>
            {
                ["$filter"] = filter,
                ["$select"] = CandidateSelect.BasicWithAddress,
                ["$top"] = "200"
            };

            return GetFirstPageAsync<CandidateWithAddress>(CandidateEndpoint, query, cancellationToken);
        }

        protected static CandidateCreateResult MapExistingCandidate(CandidateWithAddress existing)
        {
            return new CandidateCreateResult
            {
                Salutation = existing.Salutation,
                CandidateId = existing.CandidateId,
                FirstName = existing.FirstName,
                LastName = existing.LastName,
                ContactEmail = existing.ContactEmail,
                CellPhone = existing.CellPhone,
                Country = existing.Country
            };
        }

        protected async Task<CandidateCreateResult> CreateNewCandidateAsync(CandidateCreate candidate, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(candidate.PrimaryEmail))
            {
                candidate.PrimaryEmail = candidate.ContactEmail;
            }

            if (config.Defaults.CandidateTaggingEnabled && !string.IsNullOrWhiteSpace(config.Defaults.CandidateTag))
            {
                candidate.Tags =
                [
                    new Tag { Label = config.Defaults.CandidateTag }
                ];
            }

            if (!string.IsNullOrWhiteSpace(config.Defaults.PartnerSource))
            {
                candidate.PartnerSource = config.Defaults.PartnerSource;
            }

            var candidateDiagnostics = BuildCandidateCreateDiagnostics(candidate);

            logger.LogDebug("SAP: About to create new candidate via {Endpoint}. {Diagnostics}", CandidateCreateEndpoint, candidateDiagnostics);

            var response = await CreateCandidateAsync(candidate, cancellationToken);

            if (ShouldRetryWithoutTags(response, candidate))
            {
                logger.LogWarning("SAP: Candidate tagging is not enabled for this tenant. Retrying candidate create without tags.");
                candidate.Tags = null;
                candidateDiagnostics = BuildCandidateCreateDiagnostics(candidate);
                response = await CreateCandidateAsync(candidate, cancellationToken);
            }

            if (response.Success && response.HasModel && !string.IsNullOrEmpty(response.Model.Data.CandidateId))
            {
                return response.Model.Data;
            }

            if (response.HasErrorModel)
            {
                var errorMessage = response.ErrorModel.ToString() ?? "Unknown SAP Error";

                logger.LogError("SAP: Error creating candidate via {Endpoint}. {Diagnostics} Status: {StatusCode} Error: {Error}",
                    CandidateCreateEndpoint,
                    candidateDiagnostics,
                    response.StatusCode,
                    errorMessage);

                throw new CandidateCreationException(
                    $"SAP candidate create failed ({CandidateCreateEndpoint}). {candidateDiagnostics}. SAP said: {errorMessage}",
                    (int)response.StatusCode);
            }

            logger.LogError("SAP: Unknown error creating candidate via {Endpoint}. {Diagnostics} Status: {StatusCode} {StatusReason}",
                CandidateCreateEndpoint,
                candidateDiagnostics,
                response.StatusCode,
                response.StatusReason);

            throw new CandidateCreationException(
                $"SAP candidate create failed ({CandidateCreateEndpoint}). {candidateDiagnostics}. Status reason: {response.StatusReason ?? "Unexpected failure creating candidate."}",
                (int)response.StatusCode);
        }

        private static bool ShouldRetryWithoutTags(ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse> response, CandidateCreate candidate)
        {
            if (candidate.Tags == null || candidate.Tags.Length == 0 || !response.HasErrorModel)
            {
                return false;
            }

            var errorMessage = response.ErrorModel.ToString();
            return !string.IsNullOrWhiteSpace(errorMessage) &&
                   errorMessage.Contains(CandidateTaggingPermissionError, StringComparison.OrdinalIgnoreCase);
        }

        private static CandidateFindRequest BuildFindRequest(CandidateCreate candidate, string? candidateId)
        {
            return new CandidateFindRequest(
                Email: candidate.ContactEmail,
                CandidateId: candidateId,
                FirstName: candidate.FirstName,
                LastName: candidate.LastName,
                Zip: candidate.Zip,
                CellPhone: candidate.CellPhone);
        }

        private static bool ShouldRetryResolveExistingCandidate(CandidateCreationException ex)
        {
            return !string.IsNullOrWhiteSpace(ex.Message) &&
                   ex.Message.Contains(CandidateAlreadyExistsError, StringComparison.OrdinalIgnoreCase);
        }

        private static bool CanRecoverFromDuplicateCandidateCreate(CandidateMatchResult? duplicateMatch)
        {
            if (duplicateMatch?.Candidate == null ||
                duplicateMatch.IsDisqualified ||
                duplicateMatch.IsAmbiguous)
            {
                return false;
            }

            if (duplicateMatch.ConfidenceScore >= CandidateMatchRules.ReuseThreshold)
            {
                return true;
            }

            return duplicateMatch.Signals.ExactFirstNameMatch &&
                   duplicateMatch.Signals.ExactLastNameMatch;
        }

        private static string BuildCandidateEmailFilter(string emailLower)
        {
            var e = EscapeODataString(emailLower);
            return $"tolower(primaryEmail) eq '{e}' or tolower(contactEmail) eq '{e}'";
        }

        private static string BuildCandidateCreateDiagnostics(CandidateCreate candidate)
        {
            var educationCount = candidate.Education?.Results?.Count ?? 0;
            var workExperienceCount = candidate.WorkExperience?.Results?.Count ?? 0;
            var missingRequiredFields = new List<string>();

            if (string.IsNullOrWhiteSpace(candidate.FirstName))
                missingRequiredFields.Add("firstName");

            if (string.IsNullOrWhiteSpace(candidate.LastName))
                missingRequiredFields.Add("lastName");

            if (string.IsNullOrWhiteSpace(candidate.PrimaryEmail))
                missingRequiredFields.Add("primaryEmail");

            if (string.IsNullOrWhiteSpace(candidate.ContactEmail))
                missingRequiredFields.Add("contactEmail");

            if (string.IsNullOrWhiteSpace(candidate.Country))
                missingRequiredFields.Add("country");

            var missingSummary = missingRequiredFields.Count == 0
                ? "none"
                : string.Join(", ", missingRequiredFields);

            return $"email={candidate.ContactEmail}, name={candidate.FirstName} {candidate.LastName}, country={candidate.Country}, " +
                   $"hasPhone={!string.IsNullOrWhiteSpace(candidate.CellPhone)}, hasResume={candidate.Resume != null}, " +
                   $"educationCount={educationCount}, workExperienceCount={workExperienceCount}, missingRequiredFields={missingSummary}";
        }
    }
}
