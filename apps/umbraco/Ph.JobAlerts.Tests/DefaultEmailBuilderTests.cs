using Ph.JobAlerts.Models;
using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Tests generating email content
    /// </summary>
    [TestClass]
    public class DefaultEmailBuilderTests
    {
        private const string unsubscribeBaseUrl = "https://www.example.com/en/jobs/unsubscribe";

        private IJobAlert alert = null!;
        private IEmailBuilderService emailBuilderService = null!;


        [TestInitialize]
        public virtual void SetUp()
        {
            emailBuilderService = MockEmailBuilder.GetMockEmailBuilderService().Object;

            alert = new JobAlert()
            {
                SubscriptionId = new Guid("4d3e54ee-df70-4179-9359-0dc22b38542f"),
                Culture = "en-GB",
                EmailTo = "test@example.com",
                CreateDate = DateTime.Parse("2025-01-01"),
                Jobs =
                [
                    new SimpleJob()
                    {
                        Title = "Junior Consultant",
                        Location = "Liverpool",
                        Url = "https://www.example.com/en/junior-consultant"
                    },
                    new SimpleJob()
                    {
                        Title = "Senior Consultant in Neuroscience",
                        Location = "Edinburgh",
                        Url = "https://www.example.com/en/senior-consultant-neuroscience"
                    },
                    new SimpleJob()
                    {
                        Title = "Medical Consultant in London",
                        Location = "London",
                        Url = "https://www.example.com/en/medical-consultant-london"
                    }
                ]
            };
        }

        [TestMethod]
        public void GenerateUnsubscribeLink()
        {
            string unsubscribeUrl = AlertEmailBuilderService.CreateUnsubscribeUrlForAlert(unsubscribeBaseUrl, alert);

            string unsubscribeLink = AlertEmailBuilderService.GenerateLinkHrefFor(unsubscribeUrl, "unsubscribe here");

            Assert.AreEqual("https://www.example.com/en/jobs/unsubscribe?id=4d3e54ee-df70-4179-9359-0dc22b38542f&email=test%40example.com", unsubscribeUrl);

            Assert.AreEqual("<a href=\"https://www.example.com/en/jobs/unsubscribe?id=4d3e54ee-df70-4179-9359-0dc22b38542f&email=test%40example.com\" target=\"_blank\" rel=\"noopener\">unsubscribe here</a>", unsubscribeLink);
        }
    }
}
