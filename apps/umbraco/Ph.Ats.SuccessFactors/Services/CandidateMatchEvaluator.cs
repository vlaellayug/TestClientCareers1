using Ph.Ats.SuccessFactors.Models;
using Ph.BasePackage.Extensions;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Shared internal evaluator for candidate matching confidence.
    /// </summary>
    public static class CandidateMatchEvaluator
    {
        /// <summary>
        /// Selects the single best candidate from a same-email candidate set using the normalized confidence model.
        /// Applies the hard explicit-ID rule first, then ranks all remaining candidates by confidence and flags
        /// the top result as ambiguous when another reusable candidate is too close to call safely.
        /// </summary>
        /// <param name="candidates">Candidates already narrowed to the same email address.</param>
        /// <param name="req">The candidate details we are trying to match against.</param>
        /// <returns>
        /// The best evaluated match, or <c>null</c> when there are no candidates to evaluate.
        /// The returned match may still be marked ambiguous or disqualified, which callers must respect.
        /// </returns>
        public static CandidateMatchResult? SelectBestMatch(IReadOnlyList<CandidateWithAddress> candidates, CandidateFindRequest req)
        {
            if (candidates.Count == 0)
                return null;

            if (!string.IsNullOrWhiteSpace(req.CandidateId))
            {
                var idTrim = req.CandidateId.Trim();
                var exactId = candidates.FirstOrDefault(c =>
                    string.Equals(c.CandidateId, idTrim, StringComparison.OrdinalIgnoreCase));

                if (exactId != null)
                    return Evaluate(exactId, req);
            }

            var ranked = candidates
                .Select(c => Evaluate(c, req))
                .OrderByDescending(x => x.ConfidenceScore)
                .ThenByDescending(x => x.Candidate?.CreationDateTime)
                .ThenBy(x => x.Candidate?.CandidateId, StringComparer.Ordinal)
                .ToList();

            var best = ranked[0];

            if (ranked.Count > 1)
            {
                var second = ranked[1];
                var scoreDelta = best.ConfidenceScore - second.ConfidenceScore;

                if (second.ConfidenceScore >= CandidateMatchRules.ReuseThreshold && scoreDelta < CandidateMatchRules.AmbiguityDelta)
                {
                    best.IsAmbiguous = true;
                }
            }

            return best;
        }

        /// <summary>
        /// Evaluates a single candidate against the requested identity details and produces a normalized
        /// 1-100 confidence score plus the individual signals that contributed to that score.
        /// </summary>
        /// <param name="candidate">The candidate record to score.</param>
        /// <param name="req">The candidate details supplied by the current application flow.</param>
        /// <returns>
        /// A scored match result for the candidate. An explicit candidate ID match is treated as a hard
        /// high-confidence match and bypasses the softer field-based scoring rules.
        /// </returns>
        public static CandidateMatchResult Evaluate(CandidateWithAddress candidate, CandidateFindRequest req)
        {
            ArgumentNullException.ThrowIfNull(candidate);
            ArgumentNullException.ThrowIfNull(req);

            if (!string.IsNullOrWhiteSpace(req.CandidateId) &&
                string.Equals(candidate.CandidateId, req.CandidateId.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return new CandidateMatchResult
                {
                    Candidate = candidate,
                    ConfidenceScore = CandidateMatchRules.ExactCandidateIdScore,
                    Signals = new CandidateMatchSignals
                    {
                        ExactCandidateIdMatch = true
                    }
                };
            }

            var phoneMatch = !string.IsNullOrWhiteSpace(req.CellPhone) && PhoneMatches(candidate.CellPhone, req.CellPhone);
            var exactLastNameMatch = EqualsTrimmed(candidate.LastName, req.LastName);
            var partialLastNameMatch = !exactLastNameMatch && ContainsTrimmed(candidate.LastName, req.LastName);
            var exactFirstNameMatch = EqualsTrimmed(candidate.FirstName, req.FirstName);
            var partialFirstNameMatch = !exactFirstNameMatch && ContainsTrimmed(candidate.FirstName, req.FirstName);
            var exactZipMatch = !string.IsNullOrWhiteSpace(req.Zip) &&
                                !string.IsNullOrWhiteSpace(candidate.Zip) &&
                                string.Equals(candidate.Zip.CompactWhitespace(), req.Zip.CompactWhitespace(), StringComparison.OrdinalIgnoreCase);
            var matchingEmailFields = !string.IsNullOrWhiteSpace(candidate.ContactEmail) &&
                                      !string.IsNullOrWhiteSpace(candidate.PrimaryEmail) &&
                                      candidate.ContactEmail.Equals(candidate.PrimaryEmail, StringComparison.OrdinalIgnoreCase);

            var score = 0;
            if (phoneMatch) score += CandidateMatchRules.PhoneMatchScore;
            if (exactLastNameMatch) score += CandidateMatchRules.ExactLastNameScore;
            else if (partialLastNameMatch) score += CandidateMatchRules.PartialLastNameScore;

            if (exactFirstNameMatch) score += CandidateMatchRules.ExactFirstNameScore;
            else if (partialFirstNameMatch) score += CandidateMatchRules.PartialFirstNameScore;

            if (exactZipMatch) score += CandidateMatchRules.ExactZipScore;
            if (matchingEmailFields) score += CandidateMatchRules.MatchingEmailFieldsScore;

            return new CandidateMatchResult
            {
                Candidate = candidate,
                ConfidenceScore = Math.Clamp(score, CandidateMatchRules.MinimumConfidenceScore, CandidateMatchRules.ExactCandidateIdScore),
                Signals = new CandidateMatchSignals
                {
                    PhoneMatch = phoneMatch,
                    ExactLastNameMatch = exactLastNameMatch,
                    PartialLastNameMatch = partialLastNameMatch,
                    ExactFirstNameMatch = exactFirstNameMatch,
                    PartialFirstNameMatch = partialFirstNameMatch,
                    ExactZipMatch = exactZipMatch,
                    MatchingEmailFields = matchingEmailFields
                }
            };
        }

        private static bool EqualsTrimmed(string? candidateValue, string? requestValue)
        {
            if (string.IsNullOrWhiteSpace(candidateValue) || string.IsNullOrWhiteSpace(requestValue))
                return false;

            return string.Equals(candidateValue.Trim(), requestValue.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool ContainsTrimmed(string? candidateValue, string? requestValue)
        {
            if (string.IsNullOrWhiteSpace(candidateValue) || string.IsNullOrWhiteSpace(requestValue))
                return false;

            return candidateValue.Contains(requestValue.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool PhoneMatches(string? a, string? b, int minDigits = 7)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
                return false;

            var da = NormalizePhoneDigits(a);
            var db = NormalizePhoneDigits(b);

            if (da.Length < minDigits || db.Length < minDigits)
                return false;

            return da.EndsWith(db, StringComparison.Ordinal) || db.EndsWith(da, StringComparison.Ordinal);
        }

        private static string NormalizePhoneDigits(string phone)
        {
            var chars = phone.Where(char.IsDigit).ToArray();
            return new string(chars);
        }
    }
}
