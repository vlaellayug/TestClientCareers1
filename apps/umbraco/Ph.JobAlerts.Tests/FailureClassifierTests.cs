using System.Net.Mail;
using System.Net.Sockets;
using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Pins the rules in <see cref="FailureClassifier"/>. These are deliberately rigid: a refactor that flips a
    /// permanent SMTP reject to transient (or vice versa) would silently change retry behaviour in production —
    /// these tests catch that at build time.
    /// </summary>
    [TestClass]
    public class FailureClassifierTests
    {
        [TestMethod]
        public void Classify_NullException_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => FailureClassifier.Classify(null!));
        }

        // ---- SMTP transient ----

        [TestMethod]
        [DataRow(SmtpStatusCode.MailboxBusy)]
        [DataRow(SmtpStatusCode.MailboxUnavailable)]
        [DataRow(SmtpStatusCode.TransactionFailed)]
        [DataRow(SmtpStatusCode.ServiceNotAvailable)]
        [DataRow(SmtpStatusCode.ServiceClosingTransmissionChannel)]
        public void Classify_SmtpTransientStatuses_ReturnsTransient(SmtpStatusCode status)
        {
            var outcome = FailureClassifier.Classify(new SmtpException(status));

            Assert.AreEqual(SendOutcomeKind.TransientFailure, outcome.Kind);
            Assert.IsNotNull(outcome.Reason);
        }

        // ---- SMTP permanent ----

        [TestMethod]
        [DataRow(SmtpStatusCode.MailboxNameNotAllowed)]
        [DataRow(SmtpStatusCode.UserNotLocalWillForward)]
        [DataRow(SmtpStatusCode.UserNotLocalTryAlternatePath)]
        public void Classify_SmtpPermanentStatuses_ReturnsPermanent(SmtpStatusCode status)
        {
            var outcome = FailureClassifier.Classify(new SmtpException(status));

            Assert.AreEqual(SendOutcomeKind.PermanentFailure, outcome.Kind);
            Assert.IsNotNull(outcome.Reason);
        }

        [TestMethod]
        public void Classify_SmtpUnknownStatus_ReturnsTransient()
        {
            // GeneralFailure (0) is neither in our transient nor permanent set; default is transient
            // so MaxAttempts caps it instead of immediately killing the row.
            var outcome = FailureClassifier.Classify(new SmtpException(SmtpStatusCode.GeneralFailure));

            Assert.AreEqual(SendOutcomeKind.TransientFailure, outcome.Kind);
        }

        // ---- Address parsing ----

        [TestMethod]
        public void Classify_FormatException_ReturnsPermanent()
        {
            var outcome = FailureClassifier.Classify(new FormatException("Bad email address"));

            Assert.AreEqual(SendOutcomeKind.PermanentFailure, outcome.Kind);
            Assert.Contains("Bad email address", outcome.Reason ?? string.Empty);
        }

        // ---- Cancellation / timeout / network ----

        [TestMethod]
        public void Classify_TaskCanceledException_ReturnsTransient()
        {
            var outcome = FailureClassifier.Classify(new TaskCanceledException());

            Assert.AreEqual(SendOutcomeKind.TransientFailure, outcome.Kind);
        }

        [TestMethod]
        public void Classify_SocketException_ReturnsTransient()
        {
            var outcome = FailureClassifier.Classify(new SocketException());

            Assert.AreEqual(SendOutcomeKind.TransientFailure, outcome.Kind);
        }

        [TestMethod]
        public void Classify_HttpRequestException_ReturnsTransient()
        {
            var outcome = FailureClassifier.Classify(new HttpRequestException("connection refused"));

            Assert.AreEqual(SendOutcomeKind.TransientFailure, outcome.Kind);
        }

        // ---- Default fallback ----

        [TestMethod]
        public void Classify_PlainException_ReturnsTransient()
        {
            // Unknown exceptions are transient by design — MaxAttempts is the safety net so we don't
            // prematurely kill a row that might recover on retry.
            var outcome = FailureClassifier.Classify(new InvalidOperationException("something weird"));

            Assert.AreEqual(SendOutcomeKind.TransientFailure, outcome.Kind);
        }

        // ---- RequestFailedException-style heuristic (4xx in message → permanent) ----

        [TestMethod]
        public void Classify_RequestFailedException_With4xxInMessage_ReturnsPermanent()
        {
            // The classifier sniffs by type name to avoid taking an Azure.Core dependency.
            // We can't construct Azure.RequestFailedException without referencing it, so we shim a fake class
            // with the same simple type name. This proves the dispatch path; the heuristic itself (4xx → permanent)
            // is then exercised via the message content.
            var ex = new RequestFailedException("Service responded 404 Not Found");

            var outcome = FailureClassifier.Classify(ex);

            Assert.AreEqual(SendOutcomeKind.PermanentFailure, outcome.Kind);
        }

        [TestMethod]
        public void Classify_RequestFailedException_WithoutErrorCodeInMessage_ReturnsTransient()
        {
            var ex = new RequestFailedException("Network blip");

            var outcome = FailureClassifier.Classify(ex);

            Assert.AreEqual(SendOutcomeKind.TransientFailure, outcome.Kind);
        }

        /// <summary>
        /// Shim with the same simple type name (<c>RequestFailedException</c>) so the classifier's name-based
        /// dispatch (which avoids an Azure.Core reference) routes into the message heuristic branch.
        /// </summary>
        private sealed class RequestFailedException : Exception
        {
            public RequestFailedException(string message) : base(message) { }
        }
    }
}
