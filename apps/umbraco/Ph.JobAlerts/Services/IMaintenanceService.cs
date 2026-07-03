namespace Ph.JobAlerts.Services
{
    public interface IMaintenanceService
    {
        Task<int> DeleteInactiveSubscriptionsAsync(int daysSinceCreation, DateTime from);

        Task<int> DeleteExpiredSubscriptionsAsync(int expiryMonths, DateTime from);

        Task<JobAlertTableResetResult> ResetAllTablesAsync();
    }

    public sealed record JobAlertTableResetResult(int PendingSendRows, int RunRows, int SubscriptionRows);
}
