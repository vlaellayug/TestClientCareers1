using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.JobAlerts.Models;
using Ph.JobAlerts.Services;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.JobAlerts.Controllers
{
    /// <summary>
    /// API Controller used by the custom Ph.Dashboard.JobAlerts dashboard
    /// </summary>
    [PluginController("JobAlerts")]
    public sealed class DashboardApiController : UmbracoAuthorizedJsonController
    {
        private readonly ISubscriptionService subscriptionService;
        private readonly IStorageService storageService;
        private readonly IPendingSendRepository pendingSendRepository;
        private readonly IMaintenanceService maintenanceService;
        private readonly IBaseUrlResolver baseUrlResolver;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IOptions<JobAlertConfig> config;
        private readonly IOptions<FeaturesConfig> features;
        private readonly IBackOfficeSecurityAccessor backOfficeSecurityAccessor;
        private readonly IServiceScopeFactory serviceScopeFactory;
        private readonly IConfiguration configuration;

        public DashboardApiController(ISubscriptionService subscriptionService, IStorageService storageService, IPendingSendRepository pendingSendRepository, IMaintenanceService maintenanceService, IBaseUrlResolver baseUrlResolver, IWebHostEnvironment webHostEnvironment, IOptions<JobAlertConfig> config, IOptions<FeaturesConfig> features, IBackOfficeSecurityAccessor backOfficeSecurityAccessor, IServiceScopeFactory serviceScopeFactory, IConfiguration configuration)
        {
            this.subscriptionService = subscriptionService ?? throw new ArgumentNullException(nameof(subscriptionService));
            this.storageService = storageService ?? throw new ArgumentNullException(nameof(storageService));
            this.pendingSendRepository = pendingSendRepository ?? throw new ArgumentNullException(nameof(pendingSendRepository));
            this.maintenanceService = maintenanceService ?? throw new ArgumentNullException(nameof(maintenanceService));
            this.baseUrlResolver = baseUrlResolver ?? throw new ArgumentNullException(nameof(baseUrlResolver));
            this.webHostEnvironment = webHostEnvironment ?? throw new ArgumentNullException(nameof(webHostEnvironment));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.features = features ?? throw new ArgumentNullException(nameof(features));
            this.backOfficeSecurityAccessor = backOfficeSecurityAccessor ?? throw new ArgumentNullException(nameof(backOfficeSecurityAccessor));
            this.serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
            this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        /// <summary>
        /// Unsubsribes an email - intended to be called by backend users
        /// </summary>
        /// <param name="email">The email address</param>
        /// <returns>A response</returns>
        /// <remarks>
        /// /umbraco/backoffice/JobAlerts/DashboardApi/UnsubscribeEmail
        /// </remarks>
        [HttpPost]
        public async Task<IAlertResponse> UnsubscribeEmail(string email)
        {
            return await this.subscriptionService.UnsubscribeEmailAsync(email);
        }

        /// <summary>
        /// Gets stats
        /// </summary>
        /// <returns>Stats</returns>
        /// <remarks>
        /// /umbraco/backoffice/JobAlerts/DashboardApi/GetStats
        /// </remarks>
        public async Task<OverallStats> GetStats()
        {
            return await this.subscriptionService.GetStatsAsync();
        }

        /// <summary>
        /// Gets the last run stats
        /// </summary>
        /// <remarks>
        /// /umbraco/backoffice/JobAlerts/DashboardApi/GetLastRuns
        /// </remarks>
        public async Task<List<JobAlertRun>> GetLastRuns()
        {
            return await this.storageService.GetLastRunsAsync(28);
        }

        /// <summary>
        /// Returns a read-only snapshot of the JobAlerts runtime configuration. Used by the dashboard to show
        /// operators which base URL was resolved, whether the scheduler is on, and whether staging-mode
        /// recipient filtering is active.
        /// </summary>
        /// <remarks>
        /// /umbraco/backoffice/JobAlerts/DashboardApi/GetConfigSnapshot
        /// </remarks>
        public ConfigSnapshot GetConfigSnapshot()
        {
            var c = config.Value;
            var (url, source) = baseUrlResolver.ResolveWithSource();
            var allowlistPatterns = (c.RecipientAllowlist ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
            var smtpHost = GetSmtpHost();

            return new ConfigSnapshot
            {
                FeatureEnabled = features.Value.JobAlerts,
                EnvironmentName = webHostEnvironment.EnvironmentName,
                ResolvedBaseUrl = url?.ToString(),
                ResolvedBaseUrlSource = source.ToString(),
                SchedulerEnabled = c.SchedulerEnabled,
                PollingInterval = c.PollingInterval.ToString(),
                SchedulerMode = c.SchedulerMode,
                DaysBack = c.DaysBack,
                MaxAttempts = c.MaxAttempts,
                BaseBackoff = c.BaseBackoff.ToString(),
                InFlightTimeout = c.InFlightTimeout.ToString(),
                SentRetentionDays = c.SentRetentionDays,
                DeadRetentionDays = c.DeadRetentionDays,
                MaxDegreeOfParallelism = c.MaxDegreeOfParallelism,
                BatchSize = c.BatchSize,
                MaxFailuresBeforeDisabling = c.MaxFailuresBeforeDisabling,
                RecipientAllowlistActive = allowlistPatterns.Length > 0,
                RecipientAllowlistPatternCount = allowlistPatterns.Length,
                SmtpHost = smtpHost,
                SmtpIsLocalhost = IsLocalhostSmtpHost(smtpHost),
            };
        }

        /// <summary>
        /// Returns the queue's status breakdown for today's UTC bucket.
        /// </summary>
        /// <remarks>
        /// /umbraco/backoffice/JobAlerts/DashboardApi/GetQueueHealth
        /// </remarks>
        public async Task<QueueHealth> GetQueueHealth()
        {
            return await pendingSendRepository.GetHealthAsync(DateTime.UtcNow.Date, HttpContext.RequestAborted);
        }

        /// <summary>
        /// This is the internal endpoint called by the job alert dashboard to send alerts. It passes the import key along.
        /// </summary>
        /// <param name="days">The number of days backt to "look" for new jobs</param>
        /// <returns>A redirect to the actual endpoint that then returns the response</returns>
        [HttpGet]
        public RedirectResult SendAlerts([FromQuery] int days)
        {
            return Redirect(new Uri($"/Umbraco/Surface/JobAlertSending/SendAlerts?key={config.Value.SendRunKey}&days={days}", UriKind.Relative).ToString());
        }

        /// <summary>
        /// Development-only helper for creating active test subscriptions for local smoke testing.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SeedRandomSubscriptions([FromQuery] int count)
        {
            var guard = ValidateDevelopmentAdmin();
            if (guard is not null)
            {
                return guard;
            }

            var subscriptions = await CreateRandomSubscriptionsAsync(Math.Clamp(count, 1, 500), "test", HttpContext.RequestAborted);

            return Ok(new { success = true, message = $"Created {subscriptions.Count} active random job alert subscriptions.", count = subscriptions.Count });
        }

        /// <summary>
        /// Development-only helper for running the maintenance and queue cleanup pass on demand.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> RunCleanup()
        {
            var guard = ValidateDevelopmentAdmin();
            if (guard is not null)
            {
                return guard;
            }

            var c = config.Value;
            var now = DateTime.UtcNow;
            var inactiveDeleted = await maintenanceService.DeleteInactiveSubscriptionsAsync(c.DeleteInactiveAfterDays, now);
            var expiredDeleted = await maintenanceService.DeleteExpiredSubscriptionsAsync(c.ExpiryMonths, now);
            var recoveredInFlight = await pendingSendRepository.ResetStaleInFlightAsync(c.InFlightTimeout, HttpContext.RequestAborted);
            var sentPurged = await pendingSendRepository.PurgeCompletedAsync(now - TimeSpan.FromDays(c.SentRetentionDays), HttpContext.RequestAborted);
            var deadPurged = await pendingSendRepository.PurgeDeadAsync(now - TimeSpan.FromDays(c.DeadRetentionDays), HttpContext.RequestAborted);

            return Ok(new
            {
                success = true,
                message = $"Cleanup complete. Inactive deleted: {inactiveDeleted}, expired deleted: {expiredDeleted}, recovered InFlight: {recoveredInFlight}, sent purged: {sentPurged}, dead purged: {deadPurged}.",
                inactiveDeleted,
                expiredDeleted,
                recoveredInFlight,
                sentPurged,
                deadPurged
            });
        }

        /// <summary>
        /// Development-only helper for removing all Job Alert test data.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ResetTables([FromQuery] string? confirmation)
        {
            var guard = ValidateDevelopmentAdmin();
            if (guard is not null)
            {
                return guard;
            }

            const string requiredConfirmation = "RESET JOB ALERTS";
            if (!string.Equals(confirmation, requiredConfirmation, StringComparison.Ordinal))
            {
                return BadRequest(new { success = false, message = $"Confirmation phrase must be exactly '{requiredConfirmation}'." });
            }

            var result = await maintenanceService.ResetAllTablesAsync();

            return Ok(new
            {
                success = true,
                message = $"Reset complete. Pending sends removed: {result.PendingSendRows}, runs removed: {result.RunRows}, subscriptions removed: {result.SubscriptionRows}.",
                result.PendingSendRows,
                result.RunRows,
                result.SubscriptionRows
            });
        }

        /// <summary>
        /// Development-only smoke scenario that exercises concurrent sends and subscription mutations against the real services.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> RunIntegrationSmokeTest([FromQuery] int seedCount = 8)
        {
            var guard = ValidateDevelopmentAdmin();
            if (guard is not null)
            {
                return guard;
            }

            var smtpGuard = ValidateLocalhostSmtp();
            if (smtpGuard is not null)
            {
                return smtpGuard;
            }

            seedCount = Math.Clamp(seedCount, 3, 50);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted);
            timeout.CancelAfter(TimeSpan.FromMinutes(10));
            var cancellationToken = timeout.Token;

            var startedAt = DateTime.UtcNow;
            var beforeRuns = await storageService.GetLastRunsAsync(100);
            var seeded = await CreateRandomSubscriptionsAsync(seedCount, "smoke", cancellationToken, "?search=developer");
            var deleteTarget = seeded[0];

            var firstRun = RunCycleInNewScopeAsync(daysBack: 365, cancellationToken);
            await Task.Delay(TimeSpan.FromMilliseconds(750), cancellationToken);

            var secondRunStartedAt = DateTime.UtcNow;
            await RunCycleInNewScopeAsync(daysBack: 365, cancellationToken);
            var secondRunFinishedAt = DateTime.UtcNow;

            var midRunSubscriber = (await CreateRandomSubscriptionsAsync(1, "smoke-midrun", cancellationToken, "?search=developer"))[0];
            await storageService.DeleteSubscriptionAsync(deleteTarget.Id);

            await firstRun;

            var afterRuns = await storageService.GetLastRunsAsync(100);
            var newRuns = afterRuns
                .Where(r => r.StartDate >= startedAt)
                .OrderBy(r => r.StartDate)
                .ToList();

            var queueHealth = await pendingSendRepository.GetHealthAsync(DateTime.UtcNow.Date, cancellationToken);

            return Ok(new
            {
                success = true,
                message = $"Smoke test complete. Seeded {seeded.Count} subscribers, added 1 during the run, deleted 1 during the run, and observed {newRuns.Count} run row(s).",
                seededSubscribers = seeded.Count,
                deletedDuringRun = deleteTarget.Email,
                addedDuringRun = midRunSubscriber.Email,
                secondRunAttemptedAt = secondRunStartedAt,
                secondRunReturnedAt = secondRunFinishedAt,
                runRowsBefore = beforeRuns.Count,
                runRowsObserved = newRuns.Count,
                runs = newRuns.Select(r => new
                {
                    r.Id,
                    r.StartDate,
                    r.SendDate,
                    r.FinishDate,
                    r.Completed,
                    r.EmailsSent,
                    r.FailedCount,
                    r.Message
                }),
                queueHealth
            });
        }

        private async Task<IReadOnlyList<JobAlertSubscription>> CreateRandomSubscriptionsAsync(int count, string label, CancellationToken cancellationToken, string? queryOverride = null)
        {
            var queries = new[]
            {
                "?search=manager",
                "?search=engineer",
                "?search=designer",
                "?search=marketing",
                "?search=finance",
                "?location=london",
                "?team=technology",
                "?team=operations"
            };

            var created = new List<JobAlertSubscription>(count);
            var now = DateTime.UtcNow;
            for (var i = 0; i < count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var unique = Guid.NewGuid().ToString("N")[..10];
                var subscription = new JobAlertSubscription
                {
                    Id = Guid.NewGuid(),
                    Email = $"jobalert-{label}-{now:yyyyMMddHHmmss}-{i + 1}-{unique}@happydance.love",
                    Culture = "en-US",
                    CreateDate = now,
                    Query = queryOverride ?? queries[Random.Shared.Next(queries.Length)],
                    Active = true,
                    EmailsSent = 0,
                    FailedCount = 0
                };

                await storageService.CreateSubscriptionAsync(subscription);
                created.Add(subscription);
            }

            return created;
        }

        private async Task RunCycleInNewScopeAsync(int daysBack, CancellationToken cancellationToken)
        {
            await using var scope = serviceScopeFactory.CreateAsyncScope();
            var cycleService = scope.ServiceProvider.GetRequiredService<IJobAlertCycleService>();
            await cycleService.RunCycleAsync(null, daysBack, cancellationToken);
        }

        private IActionResult? ValidateLocalhostSmtp()
        {
            var smtpHost = GetSmtpHost();
            return IsLocalhostSmtpHost(smtpHost)
                ? null
                : BadRequest(new { success = false, message = $"Integration smoke test requires Umbraco SMTP host to be localhost/loopback. Current host: '{smtpHost ?? "(not set)"}'." });
        }

        private string? GetSmtpHost()
        {
            return configuration["Umbraco:CMS:Global:Smtp:Host"];
        }

        private static bool IsLocalhostSmtpHost(string? host)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                return false;
            }

            host = host.Trim();
            return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
                || string.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(host, "::1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(host, "[::1]", StringComparison.OrdinalIgnoreCase);
        }

        private IActionResult? ValidateDevelopmentAdmin()
        {
            if (!string.Equals(webHostEnvironment.EnvironmentName, "Development", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }

            var isAuthenticated = backOfficeSecurityAccessor.BackOfficeSecurity?.IsAuthenticated() ?? false;
            var isAdmin = backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser?.IsAdmin() ?? false;
            return isAuthenticated && isAdmin ? null : Forbid();
        }
    }
}
