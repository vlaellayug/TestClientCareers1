using Moq;
using Ph.EasyApply.Abstractions.Models;
using Ph.EasyApply.Api.Logging;
using Ph.EasyApply.Api.Services;
using Ph.EasyApply.GenericApi.Services;

namespace Ph.EasyApply.Tests.Services
{
    [TestClass]
    public sealed class ApplicationSubmissionServiceTests
    {
        [TestMethod]
        public async Task SubmitAsync_LogsSuccess()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var auditWriter = new Mock<IApplicationSubmissionAuditWriter>(MockBehavior.Strict);
            var completionDataService = new Mock<IApplicationCompletionDataService>(MockBehavior.Strict);

            orchestrator
                .Setup(x => x.SubmitAsync(It.IsAny<ApplicationSubmitRequest>(), "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ApplicationSubmitResponse { Success = true, CandidateId = "cand-1", SubmissionId = "sub-1" });

            completionDataService
                .Setup(x => x.StoreAsync(It.IsAny<string>(), It.IsAny<ApplicationSubmitRequest>(), It.IsAny<ApplicationSubmitResponse>(), "en-GB", It.IsAny<CancellationToken>()))
                .ReturnsAsync("hash-1");

            auditWriter
                .Setup(x => x.LogSuccessAsync(It.IsAny<string>(), "job-1", "REF-1", "en-GB", "group-1", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var inboundPayloadLogger = new Mock<IInboundPayloadLogger>(MockBehavior.Strict);
            inboundPayloadLogger
                .Setup(x => x.LogSubmission(It.IsAny<ApplicationSubmitRequest>(), It.IsAny<string>()));

            var service = new ApplicationSubmissionService(orchestrator.Object, auditWriter.Object, completionDataService.Object, inboundPayloadLogger.Object);

            var result = await service.SubmitAsync(
                new ApplicationSubmitRequest { JobId = "job-1", FormId = "form-1", JobReference = "REF-1" },
                "en-GB",
                "group-1",
                CancellationToken.None);

            Assert.IsTrue(result.Success);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.ApplicationId));
            Assert.AreEqual("hash-1", result.CompletionHash);
        }

        [TestMethod]
        public async Task SubmitAsync_LogsTypedFailureAndRethrows()
        {
            var orchestrator = new Mock<IApplicationApiOrchestrator>(MockBehavior.Strict);
            var auditWriter = new Mock<IApplicationSubmissionAuditWriter>(MockBehavior.Strict);
            var completionDataService = new Mock<IApplicationCompletionDataService>(MockBehavior.Strict);

            orchestrator
                .Setup(x => x.SubmitAsync(It.IsAny<ApplicationSubmitRequest>(), "en-GB", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ApplicationSubmissionException(ApplicationSubmissionErrorCode.AlreadyApplied, "Already applied."));

            auditWriter
                .Setup(x => x.LogFailureAsync(It.IsAny<string>(), "job-1", "REF-1", "en-GB", "group-1", "AlreadyApplied", "Already applied.", null, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var inboundPayloadLogger = new Mock<IInboundPayloadLogger>(MockBehavior.Strict);
            inboundPayloadLogger
                .Setup(x => x.LogSubmission(It.IsAny<ApplicationSubmitRequest>(), It.IsAny<string>()));

            var service = new ApplicationSubmissionService(orchestrator.Object, auditWriter.Object, completionDataService.Object, inboundPayloadLogger.Object);

            try
            {
                await service.SubmitAsync(
                    new ApplicationSubmitRequest { JobId = "job-1", FormId = "form-1", JobReference = "REF-1" },
                    "en-GB",
                    "group-1",
                    CancellationToken.None);

                Assert.Fail("Expected ApplicationSubmissionException to be thrown.");
            }
            catch (ApplicationSubmissionException ex)
            {
                Assert.AreEqual(ApplicationSubmissionErrorCode.AlreadyApplied, ex.Code);
            }
        }
    }
}
