using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Extensions;
using Ph.JobAlerts.Services;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.HostedServices;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Website.Controllers;

namespace Ph.JobAlerts.Controllers
{
    /// <summary>
    /// Controller that triggers job alerts when called.
    /// Kept as a manual lever; in normal operation the recurring <see cref="JobAlertSendingBackgroundService"/> drives the cycle.
    /// </summary>
    public sealed class JobAlertSendingController : SurfaceController
    {
        private readonly ILogger<JobAlertSendingController> logger;
        private readonly IBackgroundTaskQueue backgroundTaskQueue;
        private readonly IOptions<JobAlertConfig> config;
        private readonly IServiceScopeFactory scopeFactory;

        public JobAlertSendingController(IUmbracoContextAccessor umbracoContextAccessor, IUmbracoDatabaseFactory databaseFactory, ServiceContext services, AppCaches appCaches, IProfilingLogger profilingLogger, IPublishedUrlProvider publishedUrlProvider,
            ILogger<JobAlertSendingController> logger, IBackgroundTaskQueue backgroundTaskQueue, IOptions<JobAlertConfig> config, IServiceScopeFactory scopeFactory)
            : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.backgroundTaskQueue = backgroundTaskQueue ?? throw new ArgumentNullException(nameof(backgroundTaskQueue));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        }

        /// <summary>
        /// Use to trigger job alert sending process
        /// /Umbraco/Surface/JobAlertSending/SendAlerts?key=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx&amp;days=1
        /// </summary>
        /// <param name="key">The unique key</param>
        /// <param name="days">Override the default number of days back to determine if a job is new or not</param>
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        public ActionResult SendAlerts(string key, int? days = null, CancellationToken cancellationToken = default)
        {
            var baseUrl = Request.GetBaseUri();
            var daysBack = days ?? config.Value.DaysBack;

            if (daysBack < 1)
                return BadRequest("Job Alerts: Days back must be at least 1");

            logger.LogInformation("Job Alerts: Sending controller called at {baseUrl} with params: daysBack: {daysBack}", baseUrl, daysBack);

            if (string.IsNullOrEmpty(key) || !key.Equals(config.Value.SendRunKey, StringComparison.OrdinalIgnoreCase))
                return Unauthorized("Invalid key - job alert sending aborted. Please ensure you provide the correct key.");

            if (cancellationToken.IsCancellationRequested)
                return StatusCode(499, "Client closed request");

            backgroundTaskQueue.QueueBackgroundWorkItem(async token =>
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var cycleService = scope.ServiceProvider.GetRequiredService<IJobAlertCycleService>();
                    await cycleService.RunCycleAsync(baseUrl, daysBack, token);
                }
                catch (OperationCanceledException ex)
                {
                    logger.LogInformation(ex, "Job Alerts: background send cancelled.");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Job Alerts: background send failed.");
                }
            });

            return Content($"Job Alerts: Sending controller called at {baseUrl} with params - includeCulture: {config.Value.IncludeCulture}, daysBack: {daysBack}. It will now run in background...");
        }
    }
}
