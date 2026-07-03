namespace Ph.JobAlerts
{
    public static class JobAlertSchedulerModes
    {
        public const string FullCycle = "FullCycle";
        public const string MaintenanceOnly = "MaintenanceOnly";

        public static bool IsValid(string? value)
        {
            return string.Equals(value, FullCycle, StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, MaintenanceOnly, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsMaintenanceOnly(string? value)
        {
            return string.Equals(value, MaintenanceOnly, StringComparison.OrdinalIgnoreCase);
        }
    }
}
