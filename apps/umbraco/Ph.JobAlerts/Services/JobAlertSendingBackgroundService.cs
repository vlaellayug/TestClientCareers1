using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.BackgroundJobs;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Recurring background job that drives the job alert cycle on a fixed interval. Mirrors the pattern used by
    /// <c>Ph.ImageCrops.CropGenerationBackgroundService</c> and <c>Ph.Modules.EventsManagementBackgroundService</c>.
    /// </summary>
    /// <remarks>
    /// See https://docs.umbraco.com/umbraco-cms/reference/scheduling
    /// </remarks>
    public sealed class JobAlertSendingBackgroundService : IRecurringBackgroundJob
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly IOptions<JobAlertConfig> config;
        private readonly IOptions<FeaturesConfig> features;
        private readonly ILogger<JobAlertSendingBackgroundService> logger;
        private readonly bool safetyAssertionFailed;

        public TimeSpan Period { get; }

        // Runs on all servers; cross-instance coordination is handled by sp_getapplock inside the cycle service.
        public ServerRole[] ServerRoles { get => Enum.GetValues<ServerRole>(); }

        /// <summary>
        /// Period doesn't change at runtime.
        /// </summary>
        public event EventHandler PeriodChanged { add { } remove { } }

        public JobAlertSendingBackgroundService(IServiceScopeFactory scopeFactory, IOptions<JobAlertConfig> config, IOptions<FeaturesConfig> features, IWebHostEnvironment webHostEnvironment, ILogger<JobAlertSendingBackgroundService> logger)
        {
            this.scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.features = features ?? throw new ArgumentNullException(nameof(features));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));

            // Umbraco caches the Period at registration time so we fix it here from config. PollingInterval must be > 0.
            this.Period = this.config.Value.PollingInterval > TimeSpan.Zero
                ? this.config.Value.PollingInterval
                : TimeSpan.FromHours(1);

            // Safety assertion: outside Production, refuse to run the recurring scheduler unless a RecipientAllowlist
            // is configured. The cost of an accidental send in dev/staging is operationally bad (we'd email real
            // subscribers from a test database) and easy to make by forgetting to override config. Hard-failing the
            // scheduler — but not the app — gives a loud signal without breaking unrelated features.
            //
            // Skipped when the feature itself is off — no risk to assert against.
            var c = this.config.Value;
            var featureEnabled = features.Value.JobAlerts;
            var isProduction = webHostEnvironment.IsProduction();
            var allowlistConfigured = (c.RecipientAllowlist?.Any(p => !string.IsNullOrWhiteSpace(p)) ?? false);

            if (featureEnabled && c.SchedulerEnabled && !isProduction && !allowlistConfigured)
            {
                safetyAssertionFailed = true;
                this.logger.LogCritical(
                    "Job Alerts: SchedulerEnabled=true outside Production ({Environment}) but no RecipientAllowlist is configured. " +
                    "Refusing to start the recurring scheduler — it could send real emails to real subscribers from a non-production database. " +
                    "Either set PhCreative:JobAlerts:RecipientAllowlist to an array of patterns (e.g. [\"*@happydance.love\"]), " +
                    "or set PhCreative:JobAlerts:SchedulerEnabled=false for this environment.",
                    webHostEnvironment.EnvironmentName);
            }
        }

        private int firstTickLogged;

        public async Task RunJobAsync()
        {
            if (safetyAssertionFailed)
            {
                // The startup safety check logged a critical line explaining why; no point repeating it every tick.
                return;
            }

            if (!features.Value.JobAlerts)
            {
                // The site doesn't have the JobAlerts feature enabled, so there's no work to do here. The recurring
                // host will still tick us at the configured Period but each tick exits immediately — cheap enough.
                // (Most sites that don't use the feature will fall through this path.)
                logger.LogDebug("Job Alerts: feature disabled (PhCreative:Features:JobAlerts=false). Skipping tick.");
                return;
            }

            if (!config.Value.SchedulerEnabled)
            {
                logger.LogDebug("Job Alerts: recurring scheduler disabled (PhCreative:JobAlerts:SchedulerEnabled=false). Skipping tick.");
                return;
            }

            if (config.Value.PollingInterval <= TimeSpan.Zero)
            {
                logger.LogDebug("Job Alerts: recurring scheduler disabled because PhCreative:JobAlerts:PollingInterval is zero or negative. Skipping tick.");
                return;
            }

            try
            {
                using var scope = scopeFactory.CreateScope();
                var cycleService = scope.ServiceProvider.GetRequiredService<IJobAlertCycleService>();

                // On the very first tick, log what the base URL resolver came up with so misconfiguration is visible
                // at startup rather than waiting for a confused operator to wonder why no emails are going out.
                if (Interlocked.Exchange(ref firstTickLogged, 1) == 0)
                {
                    LogResolvedBaseUrlOnce(scope.ServiceProvider);
                }

                if (JobAlertSchedulerModes.IsMaintenanceOnly(config.Value.SchedulerMode))
                {
                    await cycleService.RunMaintenanceOnlyAsync(baseUrl: null, CancellationToken.None);
                }
                else
                {
                    await cycleService.RunCycleAsync(baseUrl: null, daysBack: null, CancellationToken.None);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Job Alerts: recurring cycle failed.");
                // Don't rethrow - let Umbraco's recurring scheduler retry on the next tick.
            }
        }

        private void LogResolvedBaseUrlOnce(IServiceProvider services)
        {
            try
            {
                var resolver = services.GetRequiredService<IBaseUrlResolver>();
                var resolved = resolver.Resolve();
                if (resolved is null)
                {
                    logger.LogWarning(
                        "Job Alerts: SchedulerEnabled=true but no base URL could be resolved. The cycle will abort each tick until one of these is set: PhCreative:JobAlerts:SiteBaseUrl, Umbraco:CMS:WebRouting:UmbracoApplicationUrl, or an Umbraco domain assigned to the home page.");
                }
                else
                {
                    logger.LogInformation("Job Alerts: scheduler will use base URL {BaseUrl} for email links.", resolved);
                }
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Job Alerts: base URL resolver probe failed at startup (will fall back to cycle-time resolution).");
            }
        }
    }
}
