using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Logging;
using Ph.EasyApply.GenericApi.Services;

namespace Ph.EasyApply.Api.Services;

/// <summary>
/// Orchestrates generic application submission, audit logging, and completion-data storage.
/// </summary>
public sealed class ApplicationSubmissionService : IApplicationSubmissionService
{
    private readonly IApplicationApiOrchestrator orchestrator;
    private readonly IApplicationSubmissionAuditWriter auditWriter;
    private readonly IApplicationCompletionDataService completionDataService;
    private readonly IInboundPayloadLogger inboundPayloadLogger;

    public ApplicationSubmissionService(IApplicationApiOrchestrator orchestrator, IApplicationSubmissionAuditWriter auditWriter, IApplicationCompletionDataService completionDataService, IInboundPayloadLogger inboundPayloadLogger)
    {
        this.orchestrator = orchestrator;
        this.auditWriter = auditWriter;
        this.completionDataService = completionDataService;
        this.inboundPayloadLogger = inboundPayloadLogger;
    }

    public async Task<ApplicationSubmitResponse> SubmitAsync(ApplicationSubmitRequest request, string? languageCode, string submissionGroupId, CancellationToken ct)
    {
        var applicationId = Guid.NewGuid().ToString("N");
        var langCode = string.IsNullOrWhiteSpace(languageCode) ? "default" : languageCode;

        // Diagnostic only; no-ops in Production and when the config flag is off.
        inboundPayloadLogger.LogSubmission(request, applicationId);

        try
        {
            var response = await orchestrator.SubmitAsync(request, languageCode, ct);
            var completionHash = await completionDataService.StoreAsync(applicationId, request, response, languageCode, ct);

            await auditWriter.LogSuccessAsync(
                applicationId,
                request.JobId,
                request.JobReference,
                langCode,
                submissionGroupId,
                ct);

            return response with
            {
                ApplicationId = applicationId,
                CompletionHash = completionHash
            };
        }
        catch (ApplicationSubmissionException ex)
        {
            await auditWriter.LogFailureAsync(
                applicationId,
                request.JobId,
                request.JobReference,
                langCode,
                submissionGroupId,
                ex.Code.ToString(),
                ex.Message,
                ex.UpstreamStatus,
                ct);

            throw;
        }
        catch (Exception)
        {
            await auditWriter.LogFailureAsync(
                applicationId,
                request.JobId,
                request.JobReference,
                langCode,
                submissionGroupId,
                ApplicationSubmissionErrorCode.Unexpected.ToString(),
                "An unexpected error occurred while submitting the application.",
                null,
                ct);

            throw;
        }
    }
}
