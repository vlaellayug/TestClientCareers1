using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services.Mocks
{
    /// <summary>
    /// Mock service for storing job alert subscriptions used for testing
    /// </summary>
    public class MockStorageService : IStorageService
    {
        protected const string CultureEnglish = "en-US";
        protected const string CultureSpanish = "es";

        private static readonly DateTime FirstRunDate = DateTime.Parse("2020-01-01 03:00");

        protected List<JobAlertRun> runs =
        [
            new JobAlertRun()
            {
                Id = 1,
                SendDate = FirstRunDate,
                EmailsSent = 67,
                FailedCount = 1
            },
            new JobAlertRun()
            {
                Id = 2,
                SendDate = FirstRunDate.AddDays(1),
                EmailsSent = 47,
                FailedCount = 0,
            },
            new JobAlertRun()
            {
                Id = 3,
                SendDate = FirstRunDate.AddDays(2),
                EmailsSent = 54,
                FailedCount = 3,
            },
            new JobAlertRun()
            {
                Id = 4,
                SendDate = FirstRunDate.AddDays(3),
                EmailsSent = 89,
                FailedCount = 0,
            },
            new JobAlertRun()
            {
                Id = 5,
                SendDate = FirstRunDate.AddDays(4),
                EmailsSent = 123,
                FailedCount = 5,
            }
        ];

        protected List<JobAlertSubscription> subscriptions =
        [
            new JobAlertSubscription()
            {
                Id = new Guid("54b3110e-a89a-4ac0-b7a8-04940d8abed8"),
                Email = "test@example.com",
                CreateDate = DateTime.Parse("2021-07-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=manager",
                EmailsSent = 0
            },
            new JobAlertSubscription()
            {
                Id = new Guid("b7578118-108c-4677-ae9f-a0615bed2c15"),
                Email = "test@example.com",
                CreateDate = DateTime.Parse("2021-05-21"),
                Culture = CultureSpanish,
                Active = true,
                Query = "?search=consultant",
                EmailsSent = 23,
                LastSendDate = DateTime.Parse("2021-07-25"),
                FailedCount = 2
            },
            new JobAlertSubscription()
            {
                Id = new Guid("603026dc-4899-478a-aa36-772e4a61df37"),
                Email = "test@example.com",
                CreateDate = DateTime.Parse("2021-05-26"),
                Culture = CultureEnglish,
                Active = true,
                Query = "?search=software+developer&location=London",
                EmailsSent = 0
            },
            new JobAlertSubscription()
            {
                Id = new Guid("062d2b09-d8ce-4876-88cb-6a9d86276843"),
                Email = "test@example.com",
                CreateDate = DateTime.Parse("2020-05-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("fd903383-3991-44c3-9eef-2f4131deb34c"),
                Email = "test@example.com",
                CreateDate = DateTime.Parse("2020-03-14"),
                Culture = CultureEnglish,
                Active = true,
                Query = "?search=&team=Planning+Analysis+supervisor",
                EmailsSent = 50,
                LastSendDate = DateTime.Parse("2021-07-25"),
                FailedCount = 0
            },
            new JobAlertSubscription()
            {
                Id = new Guid("1a9dd019-9201-4796-b783-5ac84659f430"),
                Email = "test+something@gmail.com",
                CreateDate = DateTime.Parse("2024-05-26"),
                Culture = CultureEnglish,
                Active = true,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("7159ca62-8ac3-440b-829e-802d349864d3"),
                Email = "test+something@gmail.com",
                CreateDate = DateTime.Parse("2024-05-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("43c7e19b-df6d-4d82-a441-f6abc00ad7cb"),
                Email = "test+something@gmail.com",
                CreateDate = DateTime.Parse("2024-05-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("36cae1ec-94d1-48f9-a9f0-453ccac3ab3e"),
                Email = "test+something@gmail.com",
                CreateDate = DateTime.Parse("2024-05-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("92541321-30bf-47a2-aeab-6a9dd6bae369"),
                Email = "test+something@gmail.com",
                CreateDate = DateTime.Parse("2024-05-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("e271285b-2f8d-4f5a-bad9-d7310c49a310"),
                Email = "test+something@gmail.com",
                CreateDate = DateTime.Parse("2024-05-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("bb2cfda9-087c-401c-81e0-44c646d7fe1a"),
                Email = "test+something@gmail.com",
                CreateDate = DateTime.Parse("2024-05-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("f08c1192-6488-4ce7-b744-bd3505cc21ad"),
                Email = "test+something@gmail.com",
                CreateDate = DateTime.Parse("2024-05-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("591eb640-80e5-4189-9177-638e74a92259"),
                Email = "test+something@gmail.com",
                CreateDate = DateTime.Parse("2024-05-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("57064080-cf12-402a-b12e-dc6fc145ff59"),
                Email = "test+something@gmail.com",
                CreateDate = DateTime.Parse("2024-05-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("cfbfd262-c596-451c-b432-063e026c13ff"),
                Email = "test+anotheralert@gmail.com",
                CreateDate = DateTime.Parse("2025-01-26"),
                Culture = CultureEnglish,
                Active = false,
                Query = "?search=developer"
            },
            new JobAlertSubscription()
            {
                Id = new Guid("6909ad66-feb4-446d-ab93-655d5bf3952f"),
                Email = "abc+more@gmail.com",
                CreateDate = DateTime.Parse("2025-02-12"),
                Culture = CultureEnglish,
                Active = true,
                Query = "?search=developer"
            },
        ];

        public Task<JobAlertSubscription> CreateSubscriptionAsync(JobAlertSubscription subscription)
        {
            subscriptions.Add(subscription);
            return Task.FromResult(subscription);
        }

        public Task<bool> TryCreateSubscriptionWithinLimitAsync(JobAlertSubscription subscription, string normalizedEmailPattern, DateTime newerThanDate, int maxInvitesToSend)
        {
            var split = normalizedEmailPattern.Split("%");
            var count = split.Length > 1
                ? subscriptions.Count(x => x.Email.StartsWith(split[0]) && x.Email.EndsWith(split[1]) && x.CreateDate > newerThanDate.Date)
                : subscriptions.Count(x => x.Email == normalizedEmailPattern && x.CreateDate > newerThanDate.Date);

            if (count >= maxInvitesToSend)
            {
                return Task.FromResult(false);
            }

            subscriptions.Add(subscription);
            return Task.FromResult(true);
        }

        public Task<int> DeleteAllSubscriptionsAsync(string email)
        {
            int count = subscriptions.Count(x => x.Email == email);
            subscriptions.RemoveAll(x => x.Email == email);
            return Task.FromResult(count);
        }

        public Task<int> DeleteInactiveSubscriptionsAsync(DateTime olderThanDate)
        {
            int count = subscriptions.Count(x => !x.Active && x.CreateDate < olderThanDate.Date);
            subscriptions.RemoveAll(x => !x.Active && x.CreateDate < olderThanDate.Date);
            return Task.FromResult(count);
        }

        public Task DeleteSubscriptionAsync(Guid id)
        {
            subscriptions.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }

        public Task DeleteSubscriptionAsync(JobAlertSubscription subscription)
        {
            subscriptions.RemoveAll(x => x.Id == subscription.Id);
            return Task.CompletedTask;
        }

        public Task<List<JobAlertSubscription>> GetAllSubscriptionsAsync(bool? active = null)
        {
            if (active == null)
            {
                return Task.FromResult(subscriptions);
            }
            else
            {
                var result = subscriptions.Where(x => x.Active == active.Value).ToList();
                return Task.FromResult(result);
            }
        }

        public Task<List<JobAlertSubscription>> GetAllSubscriptionsByEmailAsync(string email, TimeSpan period)
        {
            var subscriptionsDate = DateTime.Parse("2023-05-26").Subtract(period);
            var split = email.Split("%");
            List<JobAlertSubscription> result;
            if (split.Length > 1)
            {
                result = subscriptions
                    .Where(x => x.Email.StartsWith(split[0]) &&
                                x.Email.EndsWith(split[1]) &&
                                x.CreateDate > subscriptionsDate)
                    .ToList();
            }
            else
            {
                result = subscriptions
                    .Where(x => x.Email == email && x.CreateDate > subscriptionsDate)
                    .ToList();
            }
            return Task.FromResult(result);
        }

        public Task<JobAlertSubscription?> GetSubscriptionAsync(Guid id)
        {
            var subscription = subscriptions.FirstOrDefault(x => x.Id == id);
            return Task.FromResult(subscription);
        }

        public Task UpdateSubscriptionAsync(JobAlertSubscription subscription)
        {
            int index = subscriptions.FindIndex(x => x.Id == subscription.Id);
            if (index >= 0)
            {
                subscriptions[index] = subscription;
            }
            return Task.CompletedTask;
        }

        public Task<JobAlertSubscription?> ValidateSubscriptionAsync(Guid id, string email)
        {
            var subscription = subscriptions.FirstOrDefault(x => x.Id == id && x.Email == email);
            return Task.FromResult(subscription);
        }

        public Task<OverallStats> GetJobAlertStatsAsync()
        {
            var subs = subscriptions;
            var stats = new OverallStats
            {
                ActiveCount = subs.Count(x => x.Active),
                InactiveCount = subs.Count(x => !x.Active),
                EmailsSent = subs.Sum(x => x.EmailsSent),
                EmailsFailed = subs.Sum(x => x.FailedCount),
                LastSendDate = subs.Max(x => x.LastSendDate)
            };
            return Task.FromResult(stats);
        }

        public Task<JobAlertRun> StartJobAlertRunAsync(DateTime dateTime)
        {
            var id = runs.Max(x => x.Id) + 1;
            var jobAlertRun = new JobAlertRun
            {
                Id = id,
                StartDate = dateTime
            };
            runs.Add(jobAlertRun);
            return Task.FromResult(jobAlertRun);
        }

        public Task UpdateJobAlertRunAsync(JobAlertRun jobAlertRun)
        {
            int index = runs.FindIndex(x => x.Id == jobAlertRun.Id);
            if (index >= 0)
            {
                runs[index] = jobAlertRun;
            }
            return Task.CompletedTask;
        }

        public Task<List<JobAlertRun>> GetLastRunsAsync(int maxRows)
        {
            var result = runs
                .Take(maxRows)
                .OrderByDescending(x => x.SendDate)
                .ToList();
            return Task.FromResult(result);
        }

        public Task<int> DeleteExpiredSubscriptionsAsync(DateTime olderThanDate)
        {
            int count = subscriptions.Count(x => x.CreateDate < olderThanDate.Date);
            subscriptions.RemoveAll(x => !x.Active && x.CreateDate < olderThanDate.Date);
            return Task.FromResult(count);
        }

        public Task RecordSendOutcomeAsync(Guid subscriptionId, bool success, int maxFailuresBeforeDisabling, DateTime now)
        {
            var sub = subscriptions.FirstOrDefault(x => x.Id == subscriptionId);
            if (sub is null)
            {
                return Task.CompletedTask;
            }

            if (success)
            {
                sub.EmailsSent++;
                sub.FailedCount = 0;
            }
            else
            {
                sub.FailedCount++;
                if (sub.FailedCount > maxFailuresBeforeDisabling)
                {
                    sub.Active = false;
                }
            }

            sub.LastSendDate = now;
            return Task.CompletedTask;
        }
    }
}
