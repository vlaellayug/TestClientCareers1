using System.Net.Mail;
using Moq;
using Ph.JobAlerts.Models;
using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Tests
{
    public class MockEmailBuilder
    {
        public static Mock<IEmailBuilderService> GetMockEmailBuilderService()
        {
            // Arrange
            var baseUrl = new Uri("http://example.com");

            // Create a mock for IJobAlert. If you have a concrete class, you can use that instead.
            var jobAlertMock = new Mock<IJobAlert>();
            var jobAlert = jobAlertMock.Object;

            // Create the mock for IEmailBuilderService.
            var emailServiceMock = new Mock<IEmailBuilderService>();

            // Set up the methods to return dummy or expected values.
            emailServiceMock
                .Setup(s => s.GenerateAlertEmailContentFor(It.IsAny<Uri>(), It.IsAny<IJobAlert>()))
                .Returns("Mocked Alert Email Content");

            emailServiceMock
                .Setup(s => s.GenerateVerificationEmailContentFor(It.IsAny<Uri>(), It.IsAny<JobAlertSubscription>()))
                .Returns("Mocked Verification Email Content");

            emailServiceMock
                .Setup(s => s.GetAlertEmailSubjectLineFor(It.IsAny<IJobAlert>()))
                .Returns("Mocked Alert Subject");

            emailServiceMock
                .Setup(s => s.GetVerificationSubjectLine(It.IsAny<string>()))
                .Returns("Mocked Verification Subject");

            emailServiceMock
                .Setup(s => s.GetSignUpSuccessMessage(It.IsAny<string>()))
                .Returns("Mocked Sign-Up Success Message");

            emailServiceMock
                .Setup(s => s.GetFromEmail())
                .Returns(new MailAddress("no-reply@example.com"));

            emailServiceMock
                .Setup(s => s.GetUnsubscribeUrlFor(It.IsAny<Uri>(), It.IsAny<IJobAlert>()))
                .Returns("http://example.com/unsubscribe");

            emailServiceMock
                .Setup(s => s.GetVerificationUrlFor(It.IsAny<Uri>(), It.IsAny<JobAlertSubscription>()))
                .Returns("http://example.com/verify");

            emailServiceMock
                .Setup(s => s.GetResubscribeUrlFor(It.IsAny<Uri>(), It.IsAny<IJobAlert>()))
                .Returns("http://example.com/resubscribe");

            // Use the mock object in your test
            return emailServiceMock;
        }
    }
}
