using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.JobAlerts.Extensions;
using Ph.JobAlerts.Models;
using Ph.Jobs.Contracts;
using Ph.JobsBoard.Search;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Service to populate job alerts from the active subscriptions
    /// </summary>
    /// <remarks>
    /// This just "seeds" the job alerts, it doesn't send them
    /// </remarks>
    public sealed class AlertCreationService : IAlertCreationService
    {
        private readonly ISubscriptionService subscriptionService;
        private readonly IJobSearchService<AzureJobResult> jobSearchService;
        private readonly IPendingSendRepository pendingSendRepository;
        private readonly IOptions<JobAlertConfig> jobAlertConfig;
        private readonly ILogger<AlertCreationService> logger;

        internal static readonly JsonSerializerOptions PayloadJsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public AlertCreationService(ISubscriptionService subscriptionService, IJobSearchService<AzureJobResult> jobSearchService, IPendingSendRepository pendingSendRepository, IOptions<JobAlertConfig> jobAlertConfig, ILogger<AlertCreationService> logger)
        {
            this.subscriptionService = subscriptionService ?? throw new ArgumentNullException(nameof(subscriptionService));
            this.jobSearchService = jobSearchService ?? throw new ArgumentNullException(nameof(jobSearchService));
            this.pendingSendRepository = pendingSendRepository ?? throw new ArgumentNullException(nameof(pendingSendRepository));
            this.jobAlertConfig = jobAlertConfig ?? throw new ArgumentNullException(nameof(jobAlertConfig));
            this.logger = logger;
        }

        /// <summary>
        /// Populates the list of job alerts to be sent based on the active subscriptions
        /// </summary>
        /// <param name="baseUrl">The base URL of the site. Used to generate relative links in emails etc.</param>
        /// <param name="timePeriod">The time period within which a job is considered to be newly added</param>
        /// <param name="includeCulture">Whether to include the subscription culture in the job search - for invariant jobs this should be false</param>
        /// <returns>A list of alerts</returns>
        public async Task<List<IJobAlert>> CreateAlertsAsync(Uri baseUrl, TimeSpan timePeriod, bool includeCulture, CancellationToken cancellationToken = default)
        {
            var subscriptions = await subscriptionService.GetActiveSubscriptionsAsync();

            logger.LogInformation("Job Alert Creator found {subscriptions} active subscriptions...", subscriptions.Count);

            var jobAlerts = new List<IJobAlert>(subscriptions.Count);

            foreach (var subscription in subscriptions)
            {
                var alert = await CreateJobAlert(subscription, timePeriod, baseUrl, includeCulture, cancellationToken);

                if (alert != null)
                {
                    jobAlerts.Add(alert);
                }

                if (jobAlertConfig.Value.CreationDelayPeriod != TimeSpan.Zero)
                {
                    await Task.Delay(jobAlertConfig.Value.CreationDelayPeriod, cancellationToken);
                }
            }

            logger.LogInformation("Job Alert Creator created {subscriptions} alerts...", jobAlerts.Count);

            return jobAlerts;
        }

        /// <inheritdoc />
        public async Task<int> EnqueueAlertsAsync(Uri baseUrl, TimeSpan timePeriod, bool includeCulture, Guid correlationId, DateTime bucketDate, CancellationToken cancellationToken = default)
        {
            var subscriptions = await subscriptionService.GetActiveSubscriptionsAsync();
            logger.LogInformation("Job Alert Enqueuer found {Count} active subscriptions for run {CorrelationId}.", subscriptions.Count, correlationId);

            int enqueued = 0;

            foreach (var subscription in subscriptions)
            {
                cancellationToken.ThrowIfCancellationRequested();

                IJobAlert? alert;
                try
                {
                    alert = await CreateJobAlert(subscription, timePeriod, baseUrl, includeCulture, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Job Alert Enqueuer skipped subscription {SubscriptionId} for run {CorrelationId} because its saved search failed.", subscription.Id, correlationId);
                    alert = null;
                }

                if (alert is null)
                {
                    // No matching new jobs for this subscription.
                }
                else
                {
                    var payload = JsonSerializer.Serialize((JobAlert)alert, PayloadJsonOptions);
                    var inserted = await pendingSendRepository.EnqueueIfAbsentAsync(subscription.Id, bucketDate, payload, correlationId, cancellationToken);
                    if (inserted)
                    {
                        enqueued++;
                    }
                }

                // Existing throttle to avoid hammering the search index; applies to enqueue (where the search runs).
                if (jobAlertConfig.Value.CreationDelayPeriod != TimeSpan.Zero)
                {
                    await Task.Delay(jobAlertConfig.Value.CreationDelayPeriod, cancellationToken);
                }
            }

            logger.LogInformation("Job Alert Enqueuer enqueued {Enqueued} new pending sends for run {CorrelationId}.", enqueued, correlationId);
            return enqueued;
        }

        public static Task<List<IJobAlert>> CreateTestAlertAsync(Uri baseUrl, string emailTo)
        {
            var jobAlerts = new List<IJobAlert>(1);

            var alert = new JobAlert()
            {
                EmailTo = emailTo,
                SubscriptionId = Guid.NewGuid(),
                CreateDate = DateTime.Parse("2025-01-01"),
                Jobs =
                [
                    new SimpleJob()
                    {
                        Title = "Test Job One",
                        Location = "Somewhere, Some Country",
                        Team = "Finance",
                        Url = baseUrl.AbsoluteUri
                    },
                    new SimpleJob()
                    {
                        Title = "Test Job Two",
                        Location = "Someplace, Some Country",
                        Team = "Marketing",
                        Url = baseUrl.AbsoluteUri
                    },
                    new SimpleJob()
                    {
                        Title = "Test Job Three",
                        Location = "Someplace, Some Country",
                        Team = "Client Services",
                        Url = baseUrl.AbsoluteUri
                    }
                ]
            };

            jobAlerts.Add(alert);

            return Task.FromResult(jobAlerts);
        }

        /// <summary>
        /// Creates an alert object base on an individual job alert subscription that holds the jobs added for this alert
        /// </summary>
        /// <param name="subscription">The candidate subscription information</param>
        /// <param name="timePeriod">The time period within which a job is considered to be newly added</param>
        /// <param name="baseUrl">The base URL</param>
        /// <param name="includeCulture">Whether to include the subscription culture in the job search - for invariant jobs this should be false</param>
        /// <returns>An alert for this subscription</returns>
        private async Task<IJobAlert?> CreateJobAlert(JobAlertSubscription subscription, TimeSpan timePeriod, Uri baseUrl, bool includeCulture, CancellationToken cancellationToken = default)
        {
            var criteria = JobSearchCriteria.CreateFromCriteriaString(subscription.Query);

            criteria.CreatedWithin = timePeriod;
            criteria.PageSize = jobAlertConfig.Value.MaxNewJobsToFetch;
            criteria.CurrentPage = 1;

            var response = await jobSearchService.SearchJobsAsync(criteria, includeCulture ? subscription.Culture : null, disableSettingOfSession: true, cancellationToken: cancellationToken);

            if (response.HasResults)
            {
                return new JobAlert()
                {
                    SubscriptionId = subscription.Id,
                    Culture = subscription.Culture,
                    EmailTo = subscription.Email,
                    CreateDate = subscription.CreateDate,
                    Jobs = response.PagedResults.CurrentItems.Select(j => j.ToSimpleJob(baseUrl, subscription.Culture))
                };
            }

            return null;
        }
    }
}
