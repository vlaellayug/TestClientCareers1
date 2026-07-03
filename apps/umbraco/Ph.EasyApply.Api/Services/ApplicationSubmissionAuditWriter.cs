using Microsoft.Extensions.Logging;
using Ph.EasyApply.Api.Logging;
using Ph.EasyApply.Api.Logging.Models;

namespace Ph.EasyApply.Api.Services;

/// <summary>
/// Writes generic application submission audit entries to the logging store.
/// </summary>
public interface IApplicationSubmissionAuditWriter
{
    Task LogSuccessAsync(
        string applicationId,
        string? jobId,
        string? jobRef,
        string langCode,
        string submissionGroupId,
        CancellationToken ct);

    Task LogFailureAsync(
        string applicationId,
        string? jobId,
        string? jobRef,
        string langCode,
        string submissionGroupId,
        string errorCode,
        string errorMessage,
        int? upstreamStatus,
        CancellationToken ct);
}

public sealed class ApplicationSubmissionAuditWriter : IApplicationSubmissionAuditWriter
{
    private readonly IApplicationLogStorageService applicationLogStorageService;
    private readonly ILogger<ApplicationSubmissionAuditWriter> logger;

    public ApplicationSubmissionAuditWriter(
        IApplicationLogStorageService applicationLogStorageService,
        ILogger<ApplicationSubmissionAuditWriter> logger)
    {
        this.applicationLogStorageService = applicationLogStorageService;
        this.logger = logger;
    }

    public Task LogSuccessAsync(
        string applicationId,
        string? jobId,
        string? jobRef,
        string langCode,
        string submissionGroupId,
        CancellationToken ct)
    {
        return WriteAsync(
            applicationId,
            jobId,
            jobRef,
            langCode,
            ApplicationLogEntry.SuccessStatus,
            submissionGroupId,
            null,
            null,
            null,
            ct);
    }

    public Task LogFailureAsync(
        string applicationId,
        string? jobId,
        string? jobRef,
        string langCode,
        string submissionGroupId,
        string errorCode,
        string errorMessage,
        int? upstreamStatus,
        CancellationToken ct)
    {
        return WriteAsync(
            applicationId,
            jobId,
            jobRef,
            langCode,
            ApplicationLogEntry.ErrorStatus,
            submissionGroupId,
            errorCode,
            errorMessage,
            upstreamStatus,
            ct);
    }

    private async Task WriteAsync(
        string applicationId,
        string? jobId,
        string? jobRef,
        string langCode,
        string status,
        string submissionGroupId,
        string? errorCode,
        string? errorMessage,
        int? upstreamStatus,
        CancellationToken ct)
    {
        try
        {
            var entry = new ApplicationLogEntry
            {
                ApplicationId = applicationId,
                JobId = Truncate(jobId, 128),
                JobRef = Truncate(jobRef, 128),
                LangCode = Truncate(langCode, 14),
                ApplyDateUtc = DateTime.UtcNow,
                Status = status,
                SubmissionGroupId = submissionGroupId,
                ErrorCode = Truncate(errorCode, 64),
                ErrorMessage = Truncate(errorMessage, 512),
                UpstreamStatus = upstreamStatus
            };

            await applicationLogStorageService.InsertAsync(entry, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to write generic application log entry for job {JobId}.", jobId);
        }
    }

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
