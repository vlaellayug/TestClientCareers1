using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Logging.Models;

namespace Ph.EasyApply.Api.Logging;

/// <summary>
/// Diagnostic logger that records inbound generic application submission field values to Serilog
/// in non-production environments. Used to confirm which fields a front end actually submits.
/// </summary>
public interface IInboundPayloadLogger
{
    /// <summary>
    /// Logs the submitted field values for a single application submission, subject to the
    /// environment and configuration guards. File contents are never logged.
    /// </summary>
    void LogSubmission(ApplicationSubmitRequest request, string applicationId);
}

public sealed class InboundPayloadLogger : IInboundPayloadLogger
{
    private readonly IWebHostEnvironment environment;
    private readonly IOptions<InboundPayloadLoggingOptions> options;
    private readonly ILogger<InboundPayloadLogger> logger;

    public InboundPayloadLogger(
        IWebHostEnvironment environment,
        IOptions<InboundPayloadLoggingOptions> options,
        ILogger<InboundPayloadLogger> logger)
    {
        this.environment = environment;
        this.options = options;
        this.logger = logger;
    }

    public void LogSubmission(ApplicationSubmitRequest request, string applicationId)
    {
        // Hard guard: never log in Production, regardless of configuration. The config flag is a
        // second, opt-in gate so the diagnostic stays off unless explicitly enabled per environment.
        if (environment.IsProduction() || !options.Value.Enabled)
        {
            return;
        }

        try
        {
            var sb = new StringBuilder();
            sb.Append("Inbound EasyApply submission ")
              .Append("applicationId=").Append(applicationId)
              .Append(", jobId=").Append(request.JobId)
              .Append(", candidateId=").Append(request.CandidateId ?? "(none)")
              .Append(", values=").Append(request.Values.Count)
              .Append(", files=").Append(request.Files.Count)
              .AppendLine();

            foreach (var value in request.Values)
            {
                sb.Append("  • ")
                  .Append(value.Name)
                  .Append(" (fieldId=").Append(value.FieldId).Append(')')
                  .Append(value.QuestionMetadata != null ? " [question]" : string.Empty)
                  .Append(" = ")
                  .AppendLine(DescribeValue(value.Value));
            }

            foreach (var file in request.Files)
            {
                sb.Append("  • [file] ")
                  .Append(file.Name)
                  .Append(" (fieldId=").Append(file.FieldId).Append(") ")
                  .Append(file.FileName)
                  .Append(", ").Append(file.ContentType)
                  .Append(", ~").Append(EstimateBytes(file.Base64)).Append(" bytes")
                  .AppendLine(" [content redacted]");
            }

            logger.LogInformation("{InboundSubmission}", sb.ToString());
        }
        catch (Exception ex)
        {
            // Diagnostic logging must never affect the submission outcome.
            logger.LogWarning(ex, "Failed to log inbound EasyApply submission payload for application {ApplicationId}.", applicationId);
        }
    }

    private static string DescribeValue(object? value)
    {
        if (value is null)
        {
            return "(null)";
        }

        var text = value.ToString();
        return string.IsNullOrEmpty(text) ? "(empty)" : text;
    }

    private static long EstimateBytes(string? base64)
    {
        if (string.IsNullOrEmpty(base64))
        {
            return 0;
        }

        // Base64 encodes 3 bytes per 4 characters; good enough for a size hint.
        return (long)base64.Length * 3 / 4;
    }
}
