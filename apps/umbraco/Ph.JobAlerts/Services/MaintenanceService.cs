using Microsoft.Extensions.Logging;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Service for performing maintenance tasks on the job alert subscription database
    /// </summary>
    public sealed class MaintenanceService : IMaintenanceService
    {
        private readonly IStorageService storageService;
        private readonly IScopeProvider scopeProvider;
        private readonly ILogger<MaintenanceService> logger;

        public MaintenanceService(IStorageService storageService, IScopeProvider scopeProvider, ILogger<MaintenanceService> logger)
        {
            this.storageService = storageService ?? throw new ArgumentNullException(nameof(storageService));
            this.scopeProvider = scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Removes inactive subscriptions that were created so many days ago
        /// </summary>
        /// <param name="daysSinceCreation">The number of days old the subscriptions must be</param>
        /// <returns>A count of the records deleted</returns>
        public async Task<int> DeleteInactiveSubscriptionsAsync(int daysSinceCreation, DateTime from)
        {
            var ageInDays = Math.Abs(daysSinceCreation);
            daysSinceCreation = -ageInDays; // negate

            var date = from.AddDays(daysSinceCreation);

            int records = await storageService.DeleteInactiveSubscriptionsAsync(date.Date);

            logger.LogInformation("Job Alerts: Deleted {records} inactive subscriptions that were older than {ageInDays} days - since {date}", records, ageInDays, date.Date);

            return records;
        }

        /// <summary>
        /// Removes subscriptions that are older than a given expiry period
        /// </summary>
        /// <param name="expiryMonths">The number of months old a subscription has to be to be expired</param>
        /// <param name="from">The date from which we look back from - normally the current date</param>
        /// <returns>A count of the records deleted</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the expiry months is less than 1</exception>
        public async Task<int> DeleteExpiredSubscriptionsAsync(int expiryMonths, DateTime from)
        {
            if (expiryMonths < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(expiryMonths), "Expiry months period must be greater than 0");
            }

            var olderThanDate = from.AddMonths(-expiryMonths);

            int records = await storageService.DeleteExpiredSubscriptionsAsync(olderThanDate.Date);

            logger.LogInformation("Job Alerts: Deleted {records} expired subscriptions that where created more than {expiryMonths} months ago - since {date}", records, expiryMonths, olderThanDate.Date);

            return records;
        }

        /// <summary>
        /// Removes all Job Alert rows from every Job Alert table. Intended for local development test resets only.
        /// </summary>
        public async Task<JobAlertTableResetResult> ResetAllTablesAsync()
        {
            using var scope = scopeProvider.CreateScope();

            var pendingRows = await scope.Database.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM [{JobAlertConfig.JobAlertPendingSendTableName}]");
            var runRows = await scope.Database.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM [{JobAlertConfig.JobAlertRunTableName}]");
            var subscriptionRows = await scope.Database.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM [{JobAlertConfig.JobAlertTableName}]");

            await scope.Database.ExecuteAsync($"TRUNCATE TABLE [{JobAlertConfig.JobAlertPendingSendTableName}]");
            await scope.Database.ExecuteAsync($"TRUNCATE TABLE [{JobAlertConfig.JobAlertRunTableName}]");
            await scope.Database.ExecuteAsync($"TRUNCATE TABLE [{JobAlertConfig.JobAlertTableName}]");

            scope.Complete();

            logger.LogWarning(
                "Job Alerts: reset all tables. PendingSendRows={pendingRows}, RunRows={runRows}, SubscriptionRows={subscriptionRows}",
                pendingRows,
                runRows,
                subscriptionRows);

            return new JobAlertTableResetResult(pendingRows, runRows, subscriptionRows);
        }
    }
}
