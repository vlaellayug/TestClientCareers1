namespace Ph.EasyApply.Abstractions.Models
{
    /// <summary>
    /// Stable error codes returned by the generic application submission pipeline.
    /// </summary>
    public enum ApplicationSubmissionErrorCode
    {
        InvalidRequest,
        EmptyPayload,
        InvalidJson,
        CandidateMissing,
        CandidateCreationFailed,
        AlreadyApplied,
        UpstreamSubmitFailed,
        Unexpected
    }

    /// <summary>
    /// Represents a typed generic application submission failure.
    /// </summary>
    public sealed class ApplicationSubmissionException : Exception
    {
        public ApplicationSubmissionException(ApplicationSubmissionErrorCode code, string message, IReadOnlyDictionary<string, string[]>? errors = null, int? upstreamStatus = null, Exception? innerException = null)
            : base(message, innerException)
        {
            Code = code;
            Errors = errors;
            UpstreamStatus = upstreamStatus;
        }

        public ApplicationSubmissionErrorCode Code { get; }

        public IReadOnlyDictionary<string, string[]>? Errors { get; }

        public int? UpstreamStatus { get; }
    }
}
