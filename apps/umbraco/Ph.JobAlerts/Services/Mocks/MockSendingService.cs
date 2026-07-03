using Microsoft.Extensions.Options;
using Ph.JobAlerts.Models;
using System.Diagnostics;

namespace Ph.JobAlerts.Services.Mocks
{
    /// <summary>
    /// Pretends to send stuff but naughtily doesn't
    /// </summary>
    public class MockSendingService : IAlertSendingService
    {
        private readonly ISubscriptionService subscriptionService;
        private readonly IOptions<JobAlertConfig> jobAlertConfig;

        public MockSendingService(ISubscriptionService subscriptionService, IOptions<JobAlertConfig> jobAlertConfig)
        {
            this.subscriptionService = subscriptionService;
            this.jobAlertConfig = jobAlertConfig;
        }

        public async Task<SendAlertsResponse> SendAlertsAsync(Uri baseUrl, List<IJobAlert> alerts, CancellationToken cancellationToken = default)
        {
            var response = new SendAlertsResponse();

            if (alerts == null) 
            {
                return response;
            }

            var sw = new Stopwatch();
            sw.Start();

            foreach (var alert in alerts)
            {
                var ok = Random.Shared.Next(10) != 1;

                await UpdateSubscriptionAsync(alert, ok);
            }

            sw.Stop();

            response.Completed = true;
            response.TimeToComplete = sw.Elapsed;
            response.DateFinished = response.DateStarted.Add(sw.Elapsed);

            return response;
        }

        /// <inheritdoc />
        public Task<SendOutcome> SendOneAsync(Uri baseUrl, JobAlertPendingSend item, IJobAlert alert, CancellationToken cancellationToken = default)
        {
            // 10% transient failure to exercise retry paths in tests.
            return Task.FromResult(Random.Shared.Next(10) == 1
                ? SendOutcome.Transient("Mock transient failure")
                : SendOutcome.Success);
        }

        private async Task UpdateSubscriptionAsync(IJobAlert alert, bool ok)
        {
            var subscription = await subscriptionService.GetSubscriptionAsync(alert.SubscriptionId);

            if (subscription != null)
            {
                if (ok)
                {
                    subscription.EmailsSent++;
                    subscription.FailedCount = 0;
                }
                else
                {
                    subscription.FailedCount++;

                    if (subscription.FailedCount > jobAlertConfig.Value.MaxFailuresBeforeDisabling)
                    {
                        subscription.Active = false;
                    }
                }

                subscription.LastSendDate = DateTime.Now;

                await subscriptionService.UpdateSubscriptionAsync(subscription);
            }
        }
    }
}
