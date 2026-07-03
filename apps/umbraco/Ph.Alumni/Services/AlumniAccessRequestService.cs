using Microsoft.Extensions.Logging;
using Ph.Alumni.Auth;
using Ph.Alumni.Data;

namespace Ph.Alumni.Services;

public sealed class AlumniAccessRequestService : IAlumniAccessRequestService
{
    private readonly IAlumniDataAccess dal;
    private readonly IAlumniEmailSender email;
    private readonly IAlumniActivationTokenService tokens;
    private readonly IClock clock;
    private readonly ILogger<AlumniAccessRequestService> logger;

    public AlumniAccessRequestService(
        IAlumniDataAccess dal,
        IAlumniEmailSender email,
        IAlumniActivationTokenService tokens,
        IClock clock,
        ILogger<AlumniAccessRequestService> logger)
    {
        this.dal = dal;
        this.email = email;
        this.tokens = tokens;
        this.clock = clock;
        this.logger = logger;
    }

    public async Task<AlumniAccessRequestSubmitOutcome> SubmitAsync(
        AlumniAccessRequestSubmission submission,
        CancellationToken ct = default)
    {
        if (submission is null || string.IsNullOrWhiteSpace(submission.Email))
        {
            return new AlumniAccessRequestSubmitOutcome(AlumniAccessRequestSubmitResult.InvalidInput, null);
        }

        // The duplicate check and the insert must canonicalise the email
        // the same way. Inserting Email.Trim() while looking up the raw
        // value would let a request with leading/trailing whitespace bypass
        // the anti-enumeration AlreadyOnFile path and hit the unique-index
        // constraint at the DB layer.
        var normalisedEmail = submission.Email.Trim();
        var existing = await dal.GetByEmailAsync(normalisedEmail, ct);
        if (existing is not null)
        {
            // Anti-enumeration: same outcome whether the email is new, pending, or already an active alumni.
            // The caller surfaces a generic "thanks, we'll be in touch" message either way.
            logger.LogInformation(
                "[AlumniAccessRequest] Submit ignored — email {Email} already on file (status {Status}).",
                submission.Email, existing.StatusEnum);
            return new AlumniAccessRequestSubmitOutcome(AlumniAccessRequestSubmitResult.AlreadyOnFile, existing);
        }

        var record = new AlumniRecord
        {
            Email = normalisedEmail,
            FirstName = NullIfEmpty(submission.FirstName),
            LastName = NullIfEmpty(submission.LastName),
            LastPosition = NullIfEmpty(submission.LastPosition),
            Department = NullIfEmpty(submission.Department),
            LastEmployedDate = NullIfEmpty(submission.LastEmployedDate),
            Reason = NullIfEmpty(submission.Reason),
            PreferredCulture = NullIfEmpty(submission.PreferredCulture),
            StatusEnum = AlumniStatus.PendingApproval,
        };
        // The DAL wraps a synchronous NPoco call and does not observe ct
        // itself, so the cancellation check has to happen here. Without it
        // a request cancelled between the lookup above and this insert
        // would still write the row.
        ct.ThrowIfCancellationRequested();
        await dal.InsertAsync(record, ct);

        try
        {
            await email.SendAccessRequestSubmittedAsync(record, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Cancellation is a control-flow signal, not an email failure.
            // Let it propagate so the caller sees the request was cancelled.
            throw;
        }
        catch (Exception ex)
        {
            // Email failures must not roll back the request — admins can still see it in the queue.
            logger.LogError(ex, "[AlumniAccessRequest] Admin notification failed for {Email}.", record.Email);
        }

        return new AlumniAccessRequestSubmitOutcome(AlumniAccessRequestSubmitResult.Submitted, record);
    }

    public Task<IReadOnlyList<AlumniRecord>> ListPendingAsync(int pageIndex, int pageSize, CancellationToken ct = default)
        => dal.ListByStatusAsync(AlumniStatus.PendingApproval, pageIndex, pageSize, ct);

    public async Task<AlumniAccessRequestActionResult> ApproveAsync(Guid alumniKey, int approvingUserId, CancellationToken ct = default)
    {
        var alumni = await dal.GetByKeyAsync(alumniKey, ct);
        if (alumni is null) return AlumniAccessRequestActionResult.NotFound;
        if (alumni.StatusEnum != AlumniStatus.PendingApproval) return AlumniAccessRequestActionResult.NotPending;

        var token = tokens.Issue(alumni.Key, alumni.Email);

        // Send the activation email BEFORE flipping state. If the
        // alumniActivationPage content node is missing or the URL won't
        // resolve, the email service throws InvalidOperationException —
        // surface that so the admin can fix the page and re-approve,
        // rather than parking the row in PendingActivation with a dead
        // link. Other (infrastructure) failures still let approval go
        // through, since the row can be re-actioned later.
        try
        {
            await email.SendActivationEmailAsync(alumni, token, ct);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "[AlumniAccessRequest] Refusing to approve {Email}: activation page is not resolvable.", alumni.Email);
            return AlumniAccessRequestActionResult.ActivationPageMissing;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Cancellation must not be swallowed as an infrastructure failure.
            // If we let it fall through to the catch(Exception) below, the
            // approval would still mutate state after the caller asked to abort.
            throw;
        }
        catch (Exception ex)
        {
            // Treat as infrastructure failure (SMTP / network). The state
            // change below still happens; admin can resend the email out
            // of band once the issue is fixed.
            logger.LogError(ex, "[AlumniAccessRequest] Activation email failed for {Email}; approval will still proceed.", alumni.Email);
        }

        // Belt-and-suspenders: if cancellation arrived between the email send
        // and the state mutation, refuse to write. The approval-mutates-on-
        // infra-failure semantics above are intentional, but they should not
        // apply when the caller has explicitly cancelled.
        ct.ThrowIfCancellationRequested();

        alumni.StatusEnum = AlumniStatus.PendingActivation;
        alumni.ApprovedAt = clock.UtcNow;
        alumni.ApprovedByUserId = approvingUserId;
        await dal.UpdateAsync(alumni, ct);

        return AlumniAccessRequestActionResult.Success;
    }

    public async Task<AlumniAccessRequestActionResult> RejectAsync(Guid alumniKey, CancellationToken ct = default)
    {
        var alumni = await dal.GetByKeyAsync(alumniKey, ct);
        if (alumni is null) return AlumniAccessRequestActionResult.NotFound;
        if (alumni.StatusEnum != AlumniStatus.PendingApproval) return AlumniAccessRequestActionResult.NotPending;

        // The DAL is synchronous under the hood and does not observe ct,
        // so the cancellation check has to happen here before the delete.
        ct.ThrowIfCancellationRequested();
        await dal.DeleteAsync(alumni.Id, ct);
        logger.LogInformation("[AlumniAccessRequest] Rejected and deleted {AlumniKey} ({Email}).", alumni.Key, alumni.Email);
        return AlumniAccessRequestActionResult.Success;
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s!.Trim();
}
