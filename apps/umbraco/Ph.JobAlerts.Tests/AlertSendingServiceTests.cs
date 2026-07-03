using System.Net.Mail;
using Microsoft.Extensions.Options;
using Moq;
using Ph.BasePackage.Email;
using Ph.BasePackage.Services;
using Ph.JobAlerts.Models;
using Ph.JobAlerts.Services;
using Ph.JobAlerts.Services.Mocks;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Test sending alerts
    /// </summary>
    [TestClass()]
    public class AlertSendingServiceTests
    {
        private MockAlertCreationService alertCreationService = null!;
        private ISubscriptionService subscriptionService = null!;
        private readonly Uri baseUrl = new("https://www.example.com/");

        [TestInitialize]
        public virtual void SetUp()
        {
            subscriptionService = MockServiceFactory.GetMockSubscriptionService();
            alertCreationService = MockServiceFactory.GetMockAlertCreationService();
        }

        private EmailAlertSendingService GetAlertSendingService(Mock<IMailService> mockMailService)
        {
            var options = Options.Create(new JobAlertConfig());
            return new EmailAlertSendingService(mockMailService.Object, new MockEmailBuilderService(), subscriptionService, MockServiceFactory.GetMockEmailSendingServiceLogger(), options);
        }

        /// <summary>
        /// Tests email alerts that are sent successfully and that the stats are updated accordingly
        /// </summary>
        [TestMethod()]
        public async Task SendAlertsSuccessfullyTest()
        {
            var alerts = await alertCreationService.CreateAlertsAsync(baseUrl, TimeSpan.FromDays(1), false, TestContext.CancellationToken);

            var subscriptionIdToCheck = new Guid("b7578118-108c-4677-ae9f-a0615bed2c15");

            var subscriptionToCheck = await subscriptionService.GetSubscriptionAsync(subscriptionIdToCheck);

            Assert.IsNotNull(subscriptionToCheck);
            Assert.IsTrue(subscriptionToCheck.Active);

            Assert.AreEqual(23, subscriptionToCheck.EmailsSent);
            Assert.AreEqual(2, subscriptionToCheck.FailedCount);

            var alertSendingService = GetAlertSendingService(new Mock<IMailService>());
            var response = await alertSendingService.SendAlertsAsync(baseUrl, alerts, CancellationToken.None);

            Assert.IsTrue(response.Completed);
            Assert.AreEqual(5, response.EmailsSent);
            Assert.AreEqual(0, response.FailedEmails);

            subscriptionToCheck = await subscriptionService.GetSubscriptionAsync(subscriptionIdToCheck);

            Assert.IsNotNull(subscriptionToCheck);
            Assert.AreEqual(24, subscriptionToCheck.EmailsSent);
            Assert.AreEqual(0, subscriptionToCheck.FailedCount);
        }

        /// <summary>
        /// Tests email alerts that fail due to SMTP errors and that the stats are updated accordingly
        /// </summary>
        [TestMethod()]
        public async Task SendAlertsFailureTest()
        {
            var mailService = new Mock<IMailService>();

            // We ensure the mail service throws an error this time
            mailService
                .Setup(x => x.SendEmailAsync(
                    It.IsAny<MailAddress>(),
                    It.IsAny<IEmailMessage>(),
                    It.IsAny<bool?>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new SmtpException(SmtpStatusCode.MailboxUnavailable)); // or new SmtpCommandException(...)

            mailService
                .Setup(x => x.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<IEmailMessage>(),
                    It.IsAny<bool?>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new SmtpException(SmtpStatusCode.MailboxUnavailable));

            var alerts = await alertCreationService.CreateAlertsAsync(baseUrl, TimeSpan.FromDays(1), false, TestContext.CancellationToken);

            // Before value

            var subscriptionIdToCheck = new Guid("b7578118-108c-4677-ae9f-a0615bed2c15");
            var subscriptionToCheck = await subscriptionService.GetSubscriptionAsync(subscriptionIdToCheck);

            Assert.IsNotNull(subscriptionToCheck);
            Assert.IsTrue(subscriptionToCheck.Active);

            Assert.AreEqual(23, subscriptionToCheck.EmailsSent);
            Assert.AreEqual(2, subscriptionToCheck.FailedCount);

            // Send

            var alertSendingService = GetAlertSendingService(mailService);
            var response = await alertSendingService.SendAlertsAsync(baseUrl, alerts, CancellationToken.None);

            // Response values

            Assert.IsTrue(response.Completed);
            Assert.AreEqual(0, response.EmailsSent);
            Assert.AreEqual(5, response.FailedEmails);

            // Check subscription again to see it updated

            subscriptionToCheck = await subscriptionService.GetSubscriptionAsync(subscriptionIdToCheck);

            Assert.IsNotNull(subscriptionToCheck);
            Assert.AreEqual(23, subscriptionToCheck.EmailsSent);
            Assert.AreEqual(3, subscriptionToCheck.FailedCount);
        }

        /// <summary>
        /// Tests when there are no alerts (null)
        /// </summary>
        [TestMethod()]
        public async Task SendAlertsNullTest()
        {
            var mailService = new Mock<IMailService>();

            List<IJobAlert>? alerts = null;

            // Send

            var alertSendingService = GetAlertSendingService(mailService);
            var response = await alertSendingService.SendAlertsAsync(baseUrl, alerts!, CancellationToken.None);

            // Response values


            Assert.AreEqual(DateTime.Today.Date, response.DateStarted.Date);
            Assert.AreEqual(DateTime.Today.Date, response.DateFinished.Date);
            Assert.IsFalse(response.Completed);
            Assert.AreEqual(0, response.EmailsSent);
            Assert.AreEqual(0, response.FailedEmails);
        }

        public TestContext TestContext { get; set; } = null!;
    }
}
