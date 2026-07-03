namespace Ph.Ats.SuccessFactors.Models
{
    /// <summary>
    /// Normalized candidate match thresholds and scoring constants.
    /// </summary>
    public static class CandidateMatchRules
    {
        public const int ReuseThreshold = 60;
        public const int DuplicateThreshold = 85;
        public const int AmbiguityDelta = 10;

        public const int ExactCandidateIdScore = 100;
        public const int PhoneMatchScore = 35;
        public const int ExactLastNameScore = 30;
        public const int PartialLastNameScore = 10;
        public const int ExactFirstNameScore = 20;
        public const int PartialFirstNameScore = 5;
        public const int ExactZipScore = 10;
        public const int MatchingEmailFieldsScore = 5;
        public const int MinimumConfidenceScore = 1;
    }

    /// <summary>
    /// Signals that contributed to a candidate match score.
    /// </summary>
    public sealed class CandidateMatchSignals
    {
        public bool ExactCandidateIdMatch { get; init; }

        public bool PhoneMatch { get; init; }

        public bool ExactLastNameMatch { get; init; }

        public bool PartialLastNameMatch { get; init; }

        public bool ExactFirstNameMatch { get; init; }

        public bool PartialFirstNameMatch { get; init; }

        public bool ExactZipMatch { get; init; }

        public bool MatchingEmailFields { get; init; }
    }

    /// <summary>
    /// Evaluated candidate match result used internally to drive reuse and duplicate decisions.
    /// </summary>
    public sealed class CandidateMatchResult
    {
        public CandidateWithAddress? Candidate { get; init; }

        public int ConfidenceScore { get; init; }

        public CandidateMatchSignals Signals { get; init; } = new();

        public bool IsAmbiguous { get; set; }

        public bool IsDisqualified { get; init; }

        public string? Reason { get; init; }
    }

    /// <summary>
    /// Result of resolving whether to reuse an existing candidate or create a new one.
    /// </summary>
    public sealed class CandidateResolutionResult
    {
        public required CandidateCreateResult Candidate { get; init; }

        public bool ReusedExistingCandidate { get; init; }

        public int ConfidenceScore { get; init; }

        public bool EligibleForDuplicateCheck { get; init; }

        public CandidateMatchResult? MatchResult { get; init; }
    }
}
