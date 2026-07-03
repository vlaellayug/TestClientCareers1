using System.Collections.Concurrent;
using System.Net;
using Ph.Ats.SuccessFactors.Models;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Deterministic in-memory mock of the candidate service for testing purposes.
    /// </summary>
    public sealed class MockCandidateService : ISapCandidateService
    {
        private readonly ConcurrentDictionary<string, CandidateWithAddress> store = new(StringComparer.OrdinalIgnoreCase);
        private int idCounter;
        private DateTime nextCreatedUtc;

        public MockCandidateService(CandidateWithAddress? seedCandidate = null, int startingId = 6607, DateTime? startingCreatedUtc = null)
        {
            idCounter = startingId;
            nextCreatedUtc = startingCreatedUtc ?? new DateTime(2026, 01, 01, 0, 0, 0, DateTimeKind.Utc);

            var seed = seedCandidate ?? new CandidateWithAddress
            {
                CandidateId = "4927",
                FirstName = "Luise",
                LastName = "Lambert",
                PrimaryEmail = "LLambert@demo.cloud.sap",
                ContactEmail = "LLambert@demo.cloud.sap",
                CellPhone = "078704003123",
                Country = "United Kingdom",
                CreationDateTime = new DateTime(2024, 01, 01, 0, 0, 0, DateTimeKind.Utc),
                City = "Wirral",
                Zip = "CH48 6AZ"
            };

            store[seed.CandidateId] = Clone(seed);
        }

        public Task<CandidateBasic?> GetCandidateBasicByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(id))
                return Task.FromResult<CandidateBasic?>(null);

            if (!store.TryGetValue(id.Trim(), out var found))
                return Task.FromResult<CandidateBasic?>(null);

            return Task.FromResult<CandidateBasic?>(CloneBasic(found));
        }

        public Task<CandidateWithAddress?> FindCandidateAsync(CandidateFindRequest req, bool strict = false, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ArgumentNullException.ThrowIfNull(req);
            if (string.IsNullOrWhiteSpace(req.Email))
                throw new ArgumentException("Email is required.", nameof(req));

            var match = ResolveCandidateMatch(req);
            if (match?.Candidate == null || match.IsDisqualified || match.IsAmbiguous)
                return Task.FromResult<CandidateWithAddress?>(null);

            var threshold = strict ? CandidateMatchRules.DuplicateThreshold : CandidateMatchRules.ReuseThreshold;
            return Task.FromResult<CandidateWithAddress?>(match.ConfidenceScore >= threshold ? Clone(match.Candidate) : null);
        }

        public async Task<CandidateResolutionResult> ResolveCandidateAsync(CandidateCreate candidate, string? candidateId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ArgumentNullException.ThrowIfNull(candidate);
            if (string.IsNullOrWhiteSpace(candidate.PrimaryEmail))
                throw new ArgumentException("PrimaryEmail is required.", nameof(candidate));

            var match = ResolveCandidateMatch(new CandidateFindRequest(
                Email: candidate.ContactEmail.Trim(),
                CandidateId: candidateId,
                FirstName: candidate.FirstName,
                LastName: candidate.LastName,
                Zip: candidate.Zip,
                CellPhone: candidate.CellPhone));

            if (match?.Candidate != null &&
                !match.IsDisqualified &&
                !match.IsAmbiguous &&
                match.ConfidenceScore >= CandidateMatchRules.ReuseThreshold)
            {
                return new CandidateResolutionResult
                {
                    Candidate = new CandidateCreateResult
                    {
                        CandidateId = match.Candidate.CandidateId,
                        FirstName = match.Candidate.FirstName,
                        LastName = match.Candidate.LastName,
                        ContactEmail = match.Candidate.ContactEmail,
                        CellPhone = match.Candidate.CellPhone,
                        Country = match.Candidate.Country
                    },
                    ReusedExistingCandidate = true,
                    ConfidenceScore = match.ConfidenceScore,
                    EligibleForDuplicateCheck = match.ConfidenceScore >= CandidateMatchRules.DuplicateThreshold,
                    MatchResult = match
                };
            }

            var createResp = await CreateCandidateAsync(candidate, cancellationToken);
            var created = createResp.Success ? createResp.Model?.Data : null;
            if (created == null)
            {
                throw new InvalidOperationException("Mock candidate create did not return a candidate.");
            }

            return new CandidateResolutionResult
            {
                Candidate = created,
                ReusedExistingCandidate = false,
                ConfidenceScore = match?.ConfidenceScore ?? 0,
                EligibleForDuplicateCheck = false,
                MatchResult = match
            };
        }

        public async Task<CandidateCreateResult?> FindOrCreateCandidateAsync(CandidateCreate candidate, string? candidateId, CancellationToken cancellationToken = default)
        {
            var result = await ResolveCandidateAsync(candidate, candidateId, cancellationToken);
            return result.Candidate;
        }

        public Task<ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse>> CreateCandidateAsync(CandidateCreate candidate, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ArgumentNullException.ThrowIfNull(candidate);

            if (string.IsNullOrWhiteSpace(candidate.PrimaryEmail))
                return Task.FromResult(BadRequest("primaryEmail is required."));

            var existing = store.Values.FirstOrDefault(c =>
                (!string.IsNullOrWhiteSpace(c.PrimaryEmail) && c.PrimaryEmail.Equals(candidate.PrimaryEmail.Trim(), StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(c.ContactEmail) && c.ContactEmail.Equals(candidate.PrimaryEmail.Trim(), StringComparison.OrdinalIgnoreCase)));

            if (existing != null)
            {
                return Task.FromResult(Success(existing));
            }

            var newId = Interlocked.Increment(ref idCounter).ToString();
            var createdAt = nextCreatedUtc;
            nextCreatedUtc = nextCreatedUtc.AddMinutes(1);

            var created = new CandidateWithAddress
            {
                CandidateId = newId,
                FirstName = candidate.FirstName,
                LastName = candidate.LastName,
                PrimaryEmail = candidate.PrimaryEmail,
                ContactEmail = string.IsNullOrWhiteSpace(candidate.ContactEmail) ? candidate.PrimaryEmail : candidate.ContactEmail,
                CellPhone = candidate.CellPhone,
                Country = candidate.Country,
                CreationDateTime = createdAt,
                City = candidate.City,
                Zip = candidate.Zip
            };

            store[created.CandidateId] = Clone(created);

            return Task.FromResult(Success(created));
        }

        private CandidateMatchResult? ResolveCandidateMatch(CandidateFindRequest req)
        {
            var email = req.Email.Trim();

            var matches = store.Values
                .Where(c =>
                    (!string.IsNullOrWhiteSpace(c.PrimaryEmail) && c.PrimaryEmail.Equals(email, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(c.ContactEmail) && c.ContactEmail.Equals(email, StringComparison.OrdinalIgnoreCase)))
                .Select(Clone)
                .ToList();

            return CandidateMatchEvaluator.SelectBestMatch(matches, req);
        }

        private static ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse> Success(CandidateWithAddress c)
        {
            var model = new SapODataSingleResponse<CandidateCreateResult>
            {
                Data = new CandidateCreateResult
                {
                    CandidateId = c.CandidateId,
                    FirstName = c.FirstName,
                    LastName = c.LastName,
                    ContactEmail = c.ContactEmail,
                    CellPhone = c.CellPhone,
                    Country = c.Country
                }
            };

            return new ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse>
            {
                Success = true,
                StatusCode = HttpStatusCode.OK,
                StatusReason = "OK",
                Model = model
            };
        }

        private static ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse> BadRequest(string message)
        {
            return new ResponseWrapper<SapODataSingleResponse<CandidateCreateResult>, SapODataErrorResponse>
            {
                Success = false,
                StatusCode = HttpStatusCode.BadRequest,
                StatusReason = "Bad Request",
                ErrorMessage = message,
                ErrorModel = new SapODataErrorResponse
                {
                    Error = new SapODataError
                    {
                        Code = "BadRequestException",
                        Message = new SapODataErrorMessage
                        {
                            Lang = "en-US",
                            Value = message
                        }
                    }
                }
            };
        }

        private static CandidateWithAddress Clone(CandidateWithAddress c) => new()
        {
            CandidateId = c.CandidateId,
            FirstName = c.FirstName,
            LastName = c.LastName,
            PrimaryEmail = c.PrimaryEmail,
            ContactEmail = c.ContactEmail,
            CellPhone = c.CellPhone,
            Country = c.Country,
            CreationDateTime = c.CreationDateTime,
            City = c.City,
            Zip = c.Zip
        };

        private static CandidateBasic CloneBasic(CandidateWithAddress c) => new()
        {
            CandidateId = c.CandidateId,
            FirstName = c.FirstName,
            LastName = c.LastName,
            PrimaryEmail = c.PrimaryEmail,
            ContactEmail = c.ContactEmail,
            CellPhone = c.CellPhone,
            Country = c.Country,
            CreationDateTime = c.CreationDateTime
        };
    }
}
