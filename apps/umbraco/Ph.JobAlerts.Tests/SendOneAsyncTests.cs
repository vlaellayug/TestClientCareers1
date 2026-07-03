using System.Net.Mail;
using Microsoft.Extensions.Options;
using Moq;
using Ph.BasePackage.Email;
using Ph.BasePackage.Services;
using Ph.JobAlerts.Models;
using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Tests the per-row send path used by the durable drain pipeline. These complement the legacy
    /// <see cref="AlertSendingServiceTests"/> which exercise the in-memory <c>SendAlertsAsync</c> path.
    /// </summary>
    [TestClass]
    public class SendOneAsyncTests
    {
        private readonly Uri baseUrl = new("https://www.example.com/");

        // An active test subscription seeded by MockStorageService.
        private static readonly Guid ActiveSubscriptionId = new("b7578118-108c-4677-ae9f-a0615bed2c15");

        private EmailAlertSendingService BuildService(Mock<IMailService> mailService, Mock<IEmailBuilderService>? emailBuilder = null, ISubscriptionService? subs = null, JobAlertConfig? config = null)
        {
            emailBuilder ??= MockEmailBuilder.GetMockEmailBuilderService();
            subs ??= MockServiceFactory.GetMockSubscriptionService();

            return new EmailAlertSendingService(
                mailService.Object,
                emailBuilder.Object,
                subs,
                MockServiceFactory.GetMockEmailSendingServiceLogger(),
                Options.Create(config ?? new JobAlertConfig()));
        }

        private static JobAlertPendingSend NewPendingRow(Guid subscriptionId, int attemptCount = 1) =>
            new()
            {
                Id = 1,
                SubscriptionId = subscriptionId,
                BucketDate = DateTime.UtcNow.Date,
                Status = (byte)JobAlertPendingSendStatus.InFlight,
                AttemptCount = attemptCount,
                NextAttemptAt = DateTime.UtcNow,
                CorrelationId = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

        private static JobAlert NewAlert(Guid subscriptionId) =>
            new()
            {
                SubscriptionId = subscriptionId,
                EmailTo = "test@example.com",
                Culture = "en-US",
                CreateDate = DateTime.UtcNow.AddDays(-1),
                Jobs = []
            };

        [TestMethod]
        public async Task SendOneAsync_HappyPath_ReturnsSuccess()
        {
            var mailService = new Mock<IMailService>();
            mailService
                .Setup(x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var service = BuildService(mailService);
            var row = NewPendingRow(ActiveSubscriptionId);

            var outcome = await service.SendOneAsync(baseUrl, row, NewAlert(ActiveSubscriptionId), CancellationToken.None);

            Assert.AreEqual(SendOutcomeKind.Success, outcome.Kind);
            mailService.Verify(x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task SendOneAsync_MissingSubscription_ReturnsPermanent()
        {
            var mailService = new Mock<IMailService>();
            var service = BuildService(mailService);

            var ghostSubscriptionId = Guid.NewGuid(); // not in MockStorageService
            var row = NewPendingRow(ghostSubscriptionId);

            var outcome = await service.SendOneAsync(baseUrl, row, NewAlert(ghostSubscriptionId), CancellationToken.None);

            Assert.AreEqual(SendOutcomeKind.PermanentFailure, outcome.Kind);
            Assert.Contains("no longer exists", outcome.Reason ?? string.Empty);
            mailService.Verify(x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task SendOneAsync_InactiveSubscription_ReturnsPermanent()
        {
            var mailService = new Mock<IMailService>();
            var service = BuildService(mailService);

            // 54b3110e... is seeded with Active=false in MockStorageService
            var inactiveId = new Guid("54b3110e-a89a-4ac0-b7a8-04940d8abed8");
            var row = NewPendingRow(inactiveId);

            var outcome = await service.SendOneAsync(baseUrl, row, NewAlert(inactiveId), CancellationToken.None);

            Assert.AreEqual(SendOutcomeKind.PermanentFailure, outcome.Kind);
            Assert.Contains("inactive", outcome.Reason ?? string.Empty);
            mailService.Verify(x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task SendOneAsync_NullFromAddress_ReturnsTransient()
        {
            // Misconfigured "From" — surfacing as transient lets the row back off and recover once an operator
            // fixes the config, rather than instantly killing valid subscriptions.
            var mailService = new Mock<IMailService>();
            var emailBuilder = MockEmailBuilder.GetMockEmailBuilderService();
            emailBuilder.Setup(s => s.GetFromEmail()).Returns((MailAddress?)null);

            var service = BuildService(mailService, emailBuilder);
            var row = NewPendingRow(ActiveSubscriptionId);

            var outcome = await service.SendOneAsync(baseUrl, row, NewAlert(ActiveSubscriptionId), CancellationToken.None);

            Assert.AreEqual(SendOutcomeKind.TransientFailure, outcome.Kind);
            mailService.Verify(x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task SendOneAsync_SmtpTransientThrow_ReturnsTransient()
        {
            var mailService = new Mock<IMailService>();
            mailService
                .Setup(x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new SmtpException(SmtpStatusCode.MailboxBusy));

            var service = BuildService(mailService);
            var row = NewPendingRow(ActiveSubscriptionId);

            var outcome = await service.SendOneAsync(baseUrl, row, NewAlert(ActiveSubscriptionId), CancellationToken.None);

            Assert.AreEqual(SendOutcomeKind.TransientFailure, outcome.Kind);
        }

        [TestMethod]
        public async Task SendOneAsync_SmtpPermanentThrow_ReturnsPermanent()
        {
            var mailService = new Mock<IMailService>();
            mailService
                .Setup(x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new SmtpException(SmtpStatusCode.MailboxNameNotAllowed));

            var service = BuildService(mailService);
            var row = NewPendingRow(ActiveSubscriptionId);

            var outcome = await service.SendOneAsync(baseUrl, row, NewAlert(ActiveSubscriptionId), CancellationToken.None);

            Assert.AreEqual(SendOutcomeKind.PermanentFailure, outcome.Kind);
        }

        [TestMethod]
        public async Task SendOneAsync_Cancellation_Propagates()
        {
            var mailService = new Mock<IMailService>();
            mailService
                .Setup(x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new OperationCanceledException());

            var service = BuildService(mailService);
            var row = NewPendingRow(ActiveSubscriptionId);

            await Assert.ThrowsAsync<OperationCanceledException>(
                () => service.SendOneAsync(baseUrl, row, NewAlert(ActiveSubscriptionId), CancellationToken.None));
        }

        // ---- Allowlist guard (staging mode) ----

        [TestMethod]
        public async Task SendOneAsync_RecipientNotOnAllowlist_ReturnsPermanentAndDoesNotSend()
        {
            var mailService = new Mock<IMailService>();
            var config = new JobAlertConfig
            {
                RecipientAllowlist = new[] { "*@happydance.love" }
            };

            var service = BuildService(mailService, config: config);
            var row = NewPendingRow(ActiveSubscriptionId);

            // NewAlert.EmailTo is "test@example.com" — doesn't match "*@happydance.love"
            var outcome = await service.SendOneAsync(baseUrl, row, NewAlert(ActiveSubscriptionId), CancellationToken.None);

            Assert.AreEqual(SendOutcomeKind.PermanentFailure, outcome.Kind);
            Assert.Contains("allowlist", outcome.Reason ?? string.Empty);

            // No SMTP traffic at all — this is the property that makes staging shadow runs safe.
            mailService.Verify(
                x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [TestMethod]
        public async Task SendOneAsync_RecipientOnAllowlist_Sends()
        {
            var mailService = new Mock<IMailService>();
            mailService
                .Setup(x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var config = new JobAlertConfig
            {
                // Match the seeded subscription's email directly.
                RecipientAllowlist = new[] { "test@example.com" }
            };

            var service = BuildService(mailService, config: config);
            var row = NewPendingRow(ActiveSubscriptionId);

            var outcome = await service.SendOneAsync(baseUrl, row, NewAlert(ActiveSubscriptionId), CancellationToken.None);

            Assert.AreEqual(SendOutcomeKind.Success, outcome.Kind);
            mailService.Verify(
                x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [TestMethod]
        public async Task SendOneAsync_AllowlistUnset_BehavesLikeProduction()
        {
            // The most important test in this file: with the allowlist unset (the production default),
            // the guard is a no-op and the send proceeds normally. A bug here would either leak emails
            // in staging (allowlist not consulted) or break production (everyone blocked).
            var mailService = new Mock<IMailService>();
            mailService
                .Setup(x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var config = new JobAlertConfig { RecipientAllowlist = null };
            var service = BuildService(mailService, config: config);
            var row = NewPendingRow(ActiveSubscriptionId);

            var outcome = await service.SendOneAsync(baseUrl, row, NewAlert(ActiveSubscriptionId), CancellationToken.None);

            Assert.AreEqual(SendOutcomeKind.Success, outcome.Kind);
            mailService.Verify(
                x => x.SendEmailAsync(It.IsAny<MailAddress>(), It.IsAny<IEmailMessage>(), It.IsAny<bool?>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}
