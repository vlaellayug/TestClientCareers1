namespace Ph.Ats.Icims.Models
{
    /// <summary>
    /// Strongly-typed bundle produced by <c>IcimsApplicationSubmissionMapper.Map</c>. Holds
    /// every payload the four-step transaction needs without committing to an outbound shape
    /// (so the adapter can serialise <see cref="Person"/> and <see cref="Workflow"/> separately,
    /// and the resume goes through its own binary PATCH).
    /// </summary>
    public sealed class IcimsApplicationSubmission
    {
        public IcimsPersonPayload Person { get; init; } = new();

        public IcimsResumeFile? Resume { get; init; }

        public IcimsWorkflowPayload Workflow { get; init; } = new();

        /// <summary>
        /// Lower-cased email used as the lookup key in the first step of the transaction
        /// (<c>GET /people/by-email</c>). Captured separately from <see cref="IcimsPersonPayload.Email"/>
        /// to make the lookup intent explicit.
        /// </summary>
        public string? ExistingCandidateLookupEmail { get; init; }
    }
}
