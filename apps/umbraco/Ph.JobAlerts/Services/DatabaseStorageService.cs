using Ph.JobAlerts.Models;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// Service for persisting subscriptions in a database
    /// </summary>
    public sealed class DatabaseStorageService : IStorageService
    {
        private readonly IScopeProvider scopeProvider;

        public DatabaseStorageService(IScopeProvider scopeProvider)
        {
            this.scopeProvider = scopeProvider ?? throw new ArgumentNullException(nameof(scopeProvider));
        }

        /// <summary>
        /// Loads a subscription from the database
        /// </summary>
        /// <param name="id">The unique Id of the subscription</param>
        /// <returns>The subscription if found in DB, otherwise null</returns>
        public async Task<JobAlertSubscription?> GetSubscriptionAsync(Guid id)
        {
            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                return await scope.Database.SingleOrDefaultByIdAsync<JobAlertSubscription>(id);
            }
        }

        /// <summary>
        /// Creates a new subscription in the database
        /// </summary>
        /// <param name="subscription">The subscription to create</param>
        public async Task<JobAlertSubscription> CreateSubscriptionAsync(JobAlertSubscription subscription)
        {
            ArgumentNullException.ThrowIfNull(subscription);

            using (var scope = scopeProvider.CreateScope())
            {
                await scope.Database.InsertAsync(subscription);
                scope.Complete();
                return subscription;
            }
        }

        /// <inheritdoc />
        public async Task<bool> TryCreateSubscriptionWithinLimitAsync(JobAlertSubscription subscription, string normalizedEmailPattern, DateTime newerThanDate, int maxInvitesToSend)
        {
            ArgumentNullException.ThrowIfNull(subscription);

            var sql = $@"
INSERT INTO [{JobAlertConfig.JobAlertTableName}] (Id, Email, Culture, CreateDate, Query, Active, LastSendDate, EmailsSent, FailedCount)
SELECT @0, @1, @2, @3, @4, @5, NULL, @6, @7
WHERE (
    SELECT COUNT(*)
    FROM [{JobAlertConfig.JobAlertTableName}] WITH (UPDLOCK, HOLDLOCK)
    WHERE Email LIKE @8 AND CreateDate > @9
) < @10;";

            using var scope = scopeProvider.CreateScope();
            var affected = await scope.Database.ExecuteAsync(
                sql,
                subscription.Id,
                subscription.Email,
                subscription.Culture,
                subscription.CreateDate,
                subscription.Query,
                subscription.Active,
                subscription.EmailsSent,
                subscription.FailedCount,
                normalizedEmailPattern,
                newerThanDate.Date,
                maxInvitesToSend);

            scope.Complete();
            return affected > 0;
        }

        /// <summary>
        /// Saves an existing subscription to the database
        /// </summary>
        /// <param name="subscription">The subscription to update</param>
        public async Task UpdateSubscriptionAsync(JobAlertSubscription subscription)
        {
            ArgumentNullException.ThrowIfNull(subscription);

            using (var scope = scopeProvider.CreateScope())
            {
                await scope.Database.UpdateAsync(subscription);
                scope.Complete();
            }
        }

        /// <summary>
        /// Checks whether a subscription matching the Id and Email exists and returns the record if it does, otherwise returns null
        /// </summary>
        /// <param name="id">The subscription identifier</param>
        /// <param name="email">The email address</param>
        public async Task<JobAlertSubscription?> ValidateSubscriptionAsync(Guid id, string email)
        {
            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                return await scope.Database.SingleOrDefaultAsync<JobAlertSubscription>("WHERE Id = @0 AND Email = @1", id, email);
            }
        }

        /// <summary>
        /// Deletes the subscription with the given identifier
        /// </summary>
        /// <param name="id">The unique identifier of the subscription</param>
        public async Task DeleteSubscriptionAsync(Guid id)
        {
            using (var scope = scopeProvider.CreateScope())
            {
                await scope.Database.DeleteAsync(scope.Database.SingleOrDefaultById<JobAlertSubscription>(id));
                scope.Complete();
            }
        }

        /// <summary>
        /// Deletes the subscription with the given identifier
        /// </summary>
        public async Task DeleteSubscriptionAsync(JobAlertSubscription subscription)
        {
            using (var scope = scopeProvider.CreateScope())
            {
                await scope.Database.DeleteAsync(subscription);
                scope.Complete();
            }
        }

        /// <summary>
        /// Deletes ALL the subscriptions for the specified email address
        /// </summary>
        /// <param name="email">The email address to unsubscribe from all alerts</param>
        public async Task<int> DeleteAllSubscriptionsAsync(string email)
        {
            using (var scope = scopeProvider.CreateScope())
            {
                var sql = scope.SqlContext.Sql().Delete<JobAlertSubscription>().Where<JobAlertSubscription>(x => x.Email == email);
                var count = await scope.Database.ExecuteAsync(sql);
                scope.Complete();
                return count;
            }
        }

        /// <summary>
        /// Gets all subscriptions
        /// </summary>
        /// <param name="active">If true gets only active subscriptions, if false only gets inactive, if null gets all</param>
        /// <returns>A list of matching subscriptions</returns>
        public async Task<List<JobAlertSubscription>> GetAllSubscriptionsAsync(bool? active = null)
        {
            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                string sql = string.Empty;

                if (active.HasValue)
                {
                    sql = active.Value ? "WHERE Active = 1" : "WHERE Active = 0";
                }

                return await scope.Database.FetchAsync<JobAlertSubscription>(sql);
            }
        }

        /// <summary>
        /// Gets all subscriptions for a number of days for the specified email address
        /// </summary>
        /// <param name="email"></param>
        /// <param name="period"></param>
        /// <returns>A list of matching subscriptions</returns>        
        public async Task<List<JobAlertSubscription>> GetAllSubscriptionsByEmailAsync(string email, TimeSpan period)
        {
            var newerThanDate = DateTime.Now.Subtract(period);

            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                return await scope.Database.FetchAsync<JobAlertSubscription>("WHERE Email LIKE @0 AND CreateDate > @1", email, newerThanDate.Date);
            }
        }

        /// <summary>
        /// Deletes ALL inactive subscriptions that are older than a given date
        /// </summary>
        /// <param name="olderThanDate">The date the subscriptions should be older than</param>
        /// <returns>The number of records affected</returns>
        public async Task<int> DeleteInactiveSubscriptionsAsync(DateTime olderThanDate)
        {
            using (var scope = scopeProvider.CreateScope())
            {
                var sql = scope.SqlContext.Sql().Delete<JobAlertSubscription>().Where<JobAlertSubscription>(x => x.Active == false && x.CreateDate < olderThanDate.Date);
                int count = await scope.Database.ExecuteAsync(sql);
                scope.Complete();
                return count;
            }
        }

        /// <summary>
        /// Deletes subscriptions that are older than the expiry months back number
        /// </summary>
        /// <param name="olderThanDate">The date the subscriptions should be older than</param>
        /// <returns>The number of records affected</returns>
        public async Task<int> DeleteExpiredSubscriptionsAsync(DateTime olderThanDate)
        {
            using (var scope = scopeProvider.CreateScope())
            {
                var sql = scope.SqlContext.Sql().Delete<JobAlertSubscription>().Where<JobAlertSubscription>(x => x.CreateDate < olderThanDate.Date);
                int count = await scope.Database.ExecuteAsync(sql);
                scope.Complete();
                return count;
            }
        }

        /// <summary>
        /// Records the start of the job alert sending run
        /// </summary>
        /// <param name="dateTime">The date/time it started</param>
        /// <returns>A table entry record</returns>
        public async Task<JobAlertRun> StartJobAlertRunAsync(DateTime dateTime)
        {
            using (var scope = scopeProvider.CreateScope())
            {
                var run = new JobAlertRun()
                {
                    StartDate = dateTime,
                };

                await scope.Database.InsertAsync(run);
                scope.Complete();

                return run;
            }
        }

        /// <summary>
        /// Adds a job alert run eg. stats for an indvidual send
        /// </summary>
        /// <param name="jobAlertRun">The job alert run data to insert</param>
        public async Task UpdateJobAlertRunAsync(JobAlertRun jobAlertRun)
        {
            using (var scope = scopeProvider.CreateScope())
            {
                await scope.Database.UpdateAsync(jobAlertRun);
                scope.Complete();
            }
        }

        /// <summary>
        /// Gets statistics about the alerts
        /// </summary>
        /// <returns>Stats about alerts</returns>
        public async Task<OverallStats> GetJobAlertStatsAsync()
        {
            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                string sql = string.Format(@"SELECT ActiveCount, InActiveCount, EmailsSent, EmailsFailed, LastSendDate FROM
                (SELECT COUNT(*) As ActiveCount FROM {0} WHERE Active = 1) Temp,
                (SELECT COUNT(*) As InActiveCount FROM {0} WHERE Active = 0) Temp2,
                (SELECT Sum(EmailsSent) As EmailsSent FROM {0}) Temp3,
                (SELECT Sum(FailedCount) As EmailsFailed FROM {0}) Temp4,
                (SELECT Max(LastSendDate) As LastSendDate FROM {0}) Temp5", JobAlertConfig.JobAlertTableName);

                return await scope.Database.SingleAsync<OverallStats>(sql);
            }
        }

        /// <summary>
        /// Gets the data stats for the last X runs
        /// </summary>
        /// <param name="maxRows">The maximum runs to fetch</param>
        /// <returns>A list of runs</returns>
        public async Task<List<JobAlertRun>> GetLastRunsAsync(int maxRows)
        {
            if (maxRows < 1)
            {
                maxRows = 1;
            }

            using (var scope = scopeProvider.CreateScope(autoComplete: true))
            {
                var sqlQuery = scopeProvider.SqlContext.Sql()
                    .Select<JobAlertRun>()
                    .From<JobAlertRun>()
                    .OrderByDescending<JobAlertRun>(x => x.SendDate)
                    .SelectTop(maxRows);

                return await scope.Database.FetchAsync<JobAlertRun>(sqlQuery);
            }
        }

        /// <inheritdoc />
        public async Task RecordSendOutcomeAsync(Guid subscriptionId, bool success, int maxFailuresBeforeDisabling, DateTime now)
        {
            // Single atomic UPDATE so concurrent drainers don't race on FailedCount / EmailsSent / Active.
            // Logic:
            //   success → FailedCount := 0, EmailsSent := EmailsSent + 1
            //   failure → FailedCount := FailedCount + 1; deactivate if that pushes us past the threshold
            //   always  → LastSendDate := @now
            var sql = $@"
UPDATE [{JobAlertConfig.JobAlertTableName}]
   SET FailedCount = CASE WHEN @1 = 1 THEN 0 ELSE FailedCount + 1 END,
       EmailsSent  = EmailsSent + CASE WHEN @1 = 1 THEN 1 ELSE 0 END,
       LastSendDate = @3,
       Active = CASE WHEN @1 = 0 AND (FailedCount + 1) > @2 THEN 0 ELSE Active END
 WHERE Id = @0;";

            using var scope = scopeProvider.CreateScope();
            await scope.Database.ExecuteAsync(sql, subscriptionId, success ? 1 : 0, maxFailuresBeforeDisabling, now);
            scope.Complete();
        }

    }
}
