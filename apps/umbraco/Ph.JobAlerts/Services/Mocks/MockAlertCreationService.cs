using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services.Mocks
{
    /// <summary>
    /// Mock implementation of job alert creation service that returns dummy data
    /// </summary>
    public class MockAlertCreationService : IAlertCreationService
    {
        private readonly ISubscriptionService subscriptionService;

        public MockAlertCreationService(ISubscriptionService subscriptionService)
        {
            this.subscriptionService = subscriptionService ?? throw new ArgumentNullException(nameof(subscriptionService));
        }

        /// <summary>
        /// Creates some mock alerts based on the passed in subscription service
        /// </summary>
        /// <param name="baseUrl">The base URL for links</param>
        /// <param name="timePeriod">Ignored for tests</param>
        /// <param name="includeCulture">Ignored for this</param>
        /// <returns>A list of job alerts</returns>
        public async Task<List<IJobAlert>> CreateAlertsAsync(Uri baseUrl, TimeSpan timePeriod, bool includeCulture, CancellationToken cancellationToken = default)
        {
            var subscriptions = await subscriptionService.GetActiveSubscriptionsAsync();

            var alerts = new List<IJobAlert>();

            foreach (var subscription in subscriptions)
            {
                alerts.Add(new JobAlert()
                {
                    Culture = subscription.Culture,
                    EmailTo = subscription.Email,
                    SubscriptionId = subscription.Id,
                    CreateDate = subscription.CreateDate,
                    Jobs = GenerateTestJobsFor(subscription, baseUrl)
                });
            }

            return alerts;
        }

        /// <inheritdoc />
        public async Task<int> EnqueueAlertsAsync(Uri baseUrl, TimeSpan timePeriod, bool includeCulture, Guid correlationId, DateTime bucketDate, CancellationToken cancellationToken = default)
        {
            // The mock has no queue to write to; report the number of in-memory alerts that would have been enqueued.
            var alerts = await CreateAlertsAsync(baseUrl, timePeriod, includeCulture, cancellationToken);
            return alerts.Count;
        }

        /// <summary>
        /// Used to generate some fake jobs based on a subscription query
        /// </summary>
        /// <param name="subscription">The subscription</param>
        private static IEnumerable<SimpleJob> GenerateTestJobsFor(JobAlertSubscription subscription, Uri baseUrl)
        {
            switch (subscription.Query)
            {
                case "?search=consultant":
                    return
                    [
                        new SimpleJob()
                        {
                            Title = "Junior Consultant",
                            Location = "Liverpool",
                            Url = FakeUrl("junior-consultant", subscription.Culture, baseUrl)
                        },
                        new SimpleJob()
                        {
                            Title = "Senior Consultant in Neuroscience",
                            Location = "Edinburgh",
                            Url = FakeUrl("senior-consultant-neuroscience", subscription.Culture, baseUrl)
                        },
                        new SimpleJob()
                        {
                            Title = "Medical Consultant in London",
                            Location = "London",
                            Url = FakeUrl("medical-consultant-in-london", subscription.Culture, baseUrl)
                        }
                    ];

                case "?search=software+developer&location=London":
                    return
                    [
                        new SimpleJob()
                        {
                            Title = "Junior Software Developer",
                            Location = "London",
                            Url = FakeUrl("junior-software-developer", subscription.Culture, baseUrl)
                        },
                        new SimpleJob()
                        {
                            Title = "Experienced C# Developer",
                            Location = "London",
                            Url = FakeUrl("experienced-csharp-developer", subscription.Culture, baseUrl)
                        }
                    ];

                case "?search=&team=Planning+Analysis+supervisor":
                    return
                    [
                        new SimpleJob()
                        {
                            Title = "Local Town Planner (Immediate Start)",
                            Location = "Manchester",
                            Url = FakeUrl("local-town-planner", subscription.Culture, baseUrl)
                        },
                        new SimpleJob()
                        {
                            Title = "Senior Planning Analyst",
                            Location = "Newcastle",
                            Url = FakeUrl("senior-planning-analyst", subscription.Culture, baseUrl)
                        },
                        new SimpleJob()
                        {
                            Title = "Widget Analyser",
                            Location = "London",
                            Url = FakeUrl("widget-analyser-2", subscription.Culture, baseUrl)
                        }
                    ];

                default:
                    return [];
            }
        }

        private static string FakeUrl(string fragment, string culture, Uri baseUrl)
        {
            return baseUrl + culture.ToLowerInvariant() + "/jobs/" + fragment;
        }
    }
}
