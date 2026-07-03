using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.JobAlerts.Services;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;

namespace Ph.JobAlerts.Composers
{
    public sealed class RegisterComposers : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Most of these services can be replaced with Mocks when testing

            // Registers the config and validates the critical scheduler/send safety bounds at startup.
            builder.Services
                .AddOptions<JobAlertConfig>()
                .Bind(builder.Config.GetPhSection(JobAlertConfig.ConfigSectionName))
                .Validate(c => c.DaysBack is >= 1 and <= 365, "JobAlerts:DaysBack must be between 1 and 365.")
                .Validate(c => c.MaxFailuresBeforeDisabling is >= 1 and <= 50, "JobAlerts:MaxFailuresBeforeDisabling must be between 1 and 50.")
                .Validate(c => c.MaxNewJobsToFetch is >= 10 and <= 100, "JobAlerts:MaxNewJobsToFetch must be between 10 and 100.")
                .Validate(c => c.MaxInvitesToSend is >= 1 and <= 50, "JobAlerts:MaxInvitesToSend must be between 1 and 50.")
                .Validate(c => c.DeleteInactiveAfterDays is >= 1 and <= 28, "JobAlerts:DeleteInactiveAfterDays must be between 1 and 28.")
                .Validate(c => c.ExpiryMonths is >= 3 and <= 36, "JobAlerts:ExpiryMonths must be between 3 and 36.")
                .Validate(c => c.MaxDegreeOfParallelism is >= 1 and <= 32, "JobAlerts:MaxDegreeOfParallelism must be between 1 and 32.")
                .Validate(c => c.MaxAttempts is >= 1 and <= 20, "JobAlerts:MaxAttempts must be between 1 and 20.")
                .Validate(c => c.LockTimeoutSeconds is >= 0 and <= 600, "JobAlerts:LockTimeoutSeconds must be between 0 and 600.")
                .Validate(c => c.BatchSize is >= 1 and <= 10000, "JobAlerts:BatchSize must be between 1 and 10000.")
                .Validate(c => c.DeadRetentionDays is >= 1 and <= 365, "JobAlerts:DeadRetentionDays must be between 1 and 365.")
                .Validate(c => c.SentRetentionDays is >= 1 and <= 90, "JobAlerts:SentRetentionDays must be between 1 and 90.")
                .Validate(c => JobAlertSchedulerModes.IsValid(c.SchedulerMode), "JobAlerts:SchedulerMode must be FullCycle or MaintenanceOnly.")
                .Validate(c => c.InvitePeriod > TimeSpan.Zero, "JobAlerts:InvitePeriod must be greater than zero.")
                .Validate(c => c.BaseBackoff > TimeSpan.Zero, "JobAlerts:BaseBackoff must be greater than zero.")
                .Validate(c => c.InFlightTimeout > TimeSpan.Zero, "JobAlerts:InFlightTimeout must be greater than zero.")
                .ValidateOnStart();

            // Used to perist subscriptions. You can swap this with the MockStorageService for testing.
            builder.Services.AddTransient<IStorageService, DatabaseStorageService>();

            // Used to add and remove subscriptions
            builder.Services.AddTransient<ISubscriptionService, SubscriptionService>();

            // Used to generate emails
            builder.Services.AddTransient<IEmailBuilderService, AlertEmailBuilderService>();

            // Used to handle new sign-ups
            builder.Services.AddTransient<ISignUpService, SignUpService>();

            // Used to generate the job alerts
            builder.Services.AddTransient<IAlertCreationService, AlertCreationService>();

            // Used to send out the previously created alerts
            builder.Services.AddTransient<IAlertSendingService, EmailAlertSendingService>();

            // Used to perform maintenance tasks
            builder.Services.AddTransient<IMaintenanceService, MaintenanceService>();

            // Resolves the absolute base URL for email links when the cycle runs outside an HTTP request
            builder.Services.AddTransient<IBaseUrlResolver, BaseUrlResolver>();

            // Durable per-subscription work queue used by the cycle service
            builder.Services.AddTransient<IPendingSendRepository, PendingSendRepository>();

            // SQL Server session-scoped application lock used to coordinate cycles across web instances
            builder.Services.AddTransient<ISqlAppLock, SqlAppLock>();

            // Orchestrates a single alert run; shared by the HTTP trigger and the recurring background job
            builder.Services.AddTransient<IJobAlertCycleService, JobAlertCycleService>();

            // Recurring background job that drives the cycle on a fixed interval
            builder.Services.AddRecurringBackgroundJob<JobAlertSendingBackgroundService>();

            // Adds a notification when the content tree is rendering so we can remove certain nodes when job alerts disabled
            builder.AddNotificationHandler<TreeNodesRenderingNotification, JobAlertTreeRenderingNotification>();
        }
    }
}
