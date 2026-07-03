namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Classification of a single send attempt.
    /// </summary>
    public enum SendOutcomeKind
    {
        /// <summary>The email was sent successfully.</summary>
        Success,

        /// <summary>The send failed but should be retried (SMTP throttling, search throttling, transient network issue, etc).</summary>
        TransientFailure,

        /// <summary>The send failed and there is no point retrying (invalid recipient, subscription gone, etc).</summary>
        PermanentFailure
    }

    /// <summary>
    /// Result of a single send attempt against an entry in <c>JobAlertPendingSend</c>.
    /// </summary>
    public sealed record SendOutcome(SendOutcomeKind Kind, string? Reason)
    {
        public static SendOutcome Success { get; } = new(SendOutcomeKind.Success, null);
        public static SendOutcome Transient(string reason) => new(SendOutcomeKind.TransientFailure, reason);
        public static SendOutcome Permanent(string reason) => new(SendOutcomeKind.PermanentFailure, reason);
    }
}
