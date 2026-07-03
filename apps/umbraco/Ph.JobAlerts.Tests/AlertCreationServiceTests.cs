using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ph.BasePackage.Core;
using Ph.JobAlerts.Models;
using Ph.JobAlerts.Services;
using Ph.JobAlerts.Services.Mocks;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Test the generation of job alerts.
    /// </summary>
    [TestClass]
    public class AlertCreationServiceTests
    {
        private MockAlertCreationService alertCreationService = null!;

        [TestInitialize]
        public virtual void SetUp()
        {
            alertCreationService = MockServiceFactory.GetMockAlertCreationService();
        }

        [TestMethod]
        public async Task PopulateAlerts()
        {
            Uri baseUrl = new Uri("https://www.example.com/");

            var alerts = await alertCreationService.CreateAlertsAsync(baseUrl, TimeSpan.FromDays(1), includeCulture: false, TestContext.CancellationToken);

            Assert.IsInstanceOfType(alerts, typeof(List<IJobAlert>));

            Assert.HasCount(5, alerts);
        }

        [TestMethod]
        public async Task EnqueueAlertsAsync_SearchFailureForOneSubscription_ContinuesWithRemainingSubscriptions()
        {
            var subscriptionOne = new JobAlertSubscription
            {
                Id = Guid.NewGuid(),
                Email = "one@example.com",
                Culture = "en-US",
                Active = true,
                CreateDate = DateTime.UtcNow,
                Query = "?search=one"
            };
            var subscriptionTwo = new JobAlertSubscription
            {
                Id = Guid.NewGuid(),
                Email = "two@example.com",
                Culture = "en-US",
                Active = true,
                CreateDate = DateTime.UtcNow,
                Query = "?search=two"
            };

            var subscriptions = new Mock<ISubscriptionService>();
            subscriptions
                .Setup(x => x.GetActiveSubscriptionsAsync())
                .ReturnsAsync([subscriptionOne, subscriptionTwo]);

            var search = new Mock<IJobSearchService<AzureJobResult>>();
            search
                .SetupSequence(x => x.SearchJobsAsync(
                    It.IsAny<JobSearchCriteria>(),
                    It.IsAny<string?>(),
                    It.IsAny<bool>(),
                    It.IsAny<bool>(),
                    It.IsAny<bool>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new HttpRequestException("Azure Search throttled"))
                .ReturnsAsync(BuildSearchResponseWithOneJob());

            var pending = new Mock<IPendingSendRepository>();
            pending
                .Setup(x => x.EnqueueIfAbsentAsync(subscriptionTwo.Id, It.IsAny<DateTime>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var service = new AlertCreationService(
                subscriptions.Object,
                search.Object,
                pending.Object,
                Options.Create(new JobAlertConfig { CreationDelayPeriod = TimeSpan.Zero }),
                Mock.Of<ILogger<AlertCreationService>>());

            var enqueued = await service.EnqueueAlertsAsync(new Uri("https://www.example.com/"), TimeSpan.FromDays(1), includeCulture: false, Guid.NewGuid(), DateTime.UtcNow.Date, TestContext.CancellationToken);

            Assert.AreEqual(1, enqueued);
            search.Verify(x => x.SearchJobsAsync(It.IsAny<JobSearchCriteria>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
            pending.Verify(x => x.EnqueueIfAbsentAsync(subscriptionOne.Id, It.IsAny<DateTime>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
            pending.Verify(x => x.EnqueueIfAbsentAsync(subscriptionTwo.Id, It.IsAny<DateTime>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        private static IJobSearchResponse<AzureJobResult> BuildSearchResponseWithOneJob()
        {
            var job = new AzureJobResult
            {
                Id = "job-one",
                Title = "Job One",
                Urls = [new AzureJobUrl { Url = "/jobs/job-one", IsDefault = true }]
            };

            var response = new Mock<IJobSearchResponse<AzureJobResult>>();
            response.SetupGet(x => x.HasResults).Returns(true);
            response.SetupGet(x => x.PagedResults).Returns(new Paging<AzureJobResult>([job], pageSize: 10, currentPage: 1));
            return response.Object;
        }

        public TestContext TestContext { get; set; } = null!;
    }
}
