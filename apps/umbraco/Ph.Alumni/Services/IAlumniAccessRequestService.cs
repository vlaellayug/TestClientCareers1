using Ph.Alumni.Data;

namespace Ph.Alumni.Services;

public interface IAlumniAccessRequestService
{
    /// <summary>
    /// Submit a new access request. Idempotent on email — re-submitting an
    /// email that already has a row in any state returns <see cref="AlumniAccessRequestSubmitResult.AlreadyOnFile"/>
    /// without changing the row or sending another notification (we deliberately
    /// don't surface "this email exists" / "this email doesn't" differently to
    /// avoid leaking which addresses are alumni).
    /// </summary>
    Task<AlumniAccessRequestSubmitOutcome> SubmitAsync(
        AlumniAccessRequestSubmission submission,
        CancellationToken ct = default);

    /// <summary>List access requests in <see cref="AlumniStatus.PendingApproval"/>.</summary>
    Task<IReadOnlyList<AlumniRecord>> ListPendingAsync(int pageIndex, int pageSize, CancellationToken ct = default);

    /// <summary>
    /// Approve a pending request by alumni key. Flips status to
    /// <see cref="AlumniStatus.PendingActivation"/>, stamps audit fields,
    /// issues an activation token, and sends the activation email.
    /// </summary>
    Task<AlumniAccessRequestActionResult> ApproveAsync(Guid alumniKey, int approvingUserId, CancellationToken ct = default);

    /// <summary>
    /// Reject a pending request by alumni key. Deletes the row entirely
    /// (GDPR data minimisation — no rejected-applicant retention).
    /// </summary>
    Task<AlumniAccessRequestActionResult> RejectAsync(Guid alumniKey, CancellationToken ct = default);
}

public sealed record AlumniAccessRequestSubmission(
    string Email,
    string? FirstName,
    string? LastName,
    string? LastPosition,
    string? Reason,
    string? PreferredCulture = null,
    string? Department = null,
    string? LastEmployedDate = null);

public enum AlumniAccessRequestSubmitResult
{
    /// <summary>New row created and admin notification sent.</summary>
    Submitted,
    /// <summary>Email already exists in any state — no-op.</summary>
    AlreadyOnFile,
    /// <summary>Email or other required field missing.</summary>
    InvalidInput,
}

public sealed record AlumniAccessRequestSubmitOutcome(
    AlumniAccessRequestSubmitResult Result,
    AlumniRecord? Request);

public enum AlumniAccessRequestActionResult
{
    Success,
    NotFound,
    NotPending,
    /// <summary>
    /// The <c>alumniActivationPage</c> content node isn't published or
    /// can't be resolved to a URL in the alumni's culture, so the
    /// activation email would carry a dead link. Approval was refused and
    /// the row remains in <see cref="AlumniStatus.PendingApproval"/> so
    /// the admin can fix the page and re-approve.
    /// </summary>
    ActivationPageMissing,
}
