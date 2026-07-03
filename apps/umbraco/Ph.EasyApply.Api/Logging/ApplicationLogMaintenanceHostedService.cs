using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.EasyApply.Api.Logging.Models;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Infrastructure.HostedServices;

namespace Ph.EasyApply.Api.Logging
{
    /// <summary>
    /// Recurring hosted service for application log maintenance tasks
    /// </summary>
    public sealed class ApplicationLogMaintenanceHostedService : RecurringHostedServiceBase
    {
        private readonly IApplicationLogMaintenanceService maintenanceService;
        private readonly ApplicationLogMaintenanceOptions options;
        private readonly ILogger<ApplicationLogMaintenanceHostedService> logger;

        public ApplicationLogMaintenanceHostedService(ILogger<ApplicationLogMaintenanceHostedService> logger, IApplicationLogMaintenanceService maintenanceService, IOptions<ApplicationLogMaintenanceOptions> options, ICronTabParser cronTabParser)
            : base(logger, period: options.Value.Period, delay: RecurringHostedServiceBase.GetDelay(options.Value.FirstRunTimeCron ?? string.Empty, cronTabParser, logger, DefaultDelay))
        {
            this.logger = logger;
            this.maintenanceService = maintenanceService ?? throw new ArgumentNullException(nameof(maintenanceService));
            this.options = options.Value ?? throw new ArgumentNullException(nameof(options));
        }

        public override async Task PerformExecuteAsync(object? state)
        {
            try
            {
                // Enforce a hard minimum of 40 days to protect the aggregation logic
                var safeRetentionDays = Math.Max(options.RetentionDays, 40);

                if (options.RetentionDays < 40)
                {
                    logger.LogWarning("Configured application log retention ({ConfiguredDays} days) is too low to safely aggregate full-month statistics. Overriding to {SafeDays} days.", options.RetentionDays, safeRetentionDays);
                }

                // 1) Aggregate last closed month (safe to rerun)
                await maintenanceService.AggregatePreviousMonthAsync();

                // 2) Purge raw attempt rows beyond retention
                await maintenanceService.PurgeWithRetentionAsync(safeRetentionDays);

                logger.LogInformation("Application log maintenance complete (retentionDays={RetentionDays}).", safeRetentionDays);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Application log maintenance failed.");
            }
        }
    }
}