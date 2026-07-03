using System.Net.Mail;
using System.Net.Sockets;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Maps exceptions thrown by the send pipeline to a <see cref="SendOutcome"/> classification.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="SendOutcomeKind.TransientFailure"/> for unknown exceptions; the <c>MaxAttempts</c>
    /// safety net is what ultimately stops a permanently-broken row from retrying forever.
    /// </remarks>
    public static class FailureClassifier
    {
        public static SendOutcome Classify(Exception ex)
        {
            ArgumentNullException.ThrowIfNull(ex);

            return ex switch
            {
                FormatException => SendOutcome.Permanent($"Invalid address format: {ex.Message}"),

                SmtpException smtp => ClassifySmtp(smtp),

                // Azure.Search and other HTTP-driven clients usually surface a status code on the exception.
                // We don't reference Azure.Core here to avoid a new dependency, so we sniff by name and the
                // Status property via reflection-free duck-typing isn't worth it — keep it simple and treat
                // anything with "RequestFailedException" or that contains a 429/5xx hint as transient.
                _ when ex.GetType().Name == "RequestFailedException" => ClassifyByMessage(ex, defaultKind: SendOutcomeKind.TransientFailure),

                TaskCanceledException => SendOutcome.Transient("Send timed out"),
                SocketException => SendOutcome.Transient($"Socket error: {ex.Message}"),
                HttpRequestException => SendOutcome.Transient($"Network error: {ex.Message}"),

                _ => SendOutcome.Transient(ex.Message)
            };
        }

        private static SendOutcome ClassifySmtp(SmtpException ex)
        {
            return ex.StatusCode switch
            {
                SmtpStatusCode.MailboxBusy
                    or SmtpStatusCode.MailboxUnavailable
                    or SmtpStatusCode.TransactionFailed
                    or SmtpStatusCode.ServiceNotAvailable
                    or SmtpStatusCode.ServiceClosingTransmissionChannel
                    => SendOutcome.Transient($"SMTP transient: {ex.StatusCode} {ex.Message}"),

                // 5xx permanent rejects (bad recipient, etc) — no point retrying.
                SmtpStatusCode.MailboxNameNotAllowed
                    or SmtpStatusCode.UserNotLocalWillForward
                    or SmtpStatusCode.UserNotLocalTryAlternatePath
                    => SendOutcome.Permanent($"SMTP permanent: {ex.StatusCode} {ex.Message}"),

                _ => SendOutcome.Transient($"SMTP unknown ({ex.StatusCode}): {ex.Message}")
            };
        }

        private static SendOutcome ClassifyByMessage(Exception ex, SendOutcomeKind defaultKind)
        {
            // Pragmatic: search providers' permanent failures (400/404/auth) shouldn't keep retrying.
            // We don't have a strongly-typed status here, so fall back to the message heuristic.
            var msg = ex.Message ?? string.Empty;
            if (msg.Contains("401") || msg.Contains("403") || msg.Contains("404") || msg.Contains("400"))
            {
                return SendOutcome.Permanent(msg);
            }

            return defaultKind == SendOutcomeKind.PermanentFailure
                ? SendOutcome.Permanent(msg)
                : SendOutcome.Transient(msg);
        }
    }
}
