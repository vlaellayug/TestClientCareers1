using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services.Mocks
{
    /// <summary>
    /// Mock storage system for Dan to test stuff with :)
    /// </summary>
    public class DanStorageService : MockStorageService
    {
        public DanStorageService()
        {
            subscriptions =
            [
                new JobAlertSubscription()
                {
                    Id = new Guid("99d8871b-82cf-4862-b6f9-919f7efc1c8a"),
                    Email = "dan@happydance.love",
                    CreateDate = DateTime.Parse("2021-07-28"),
                    Culture = CultureEnglish,
                    Active = true,
                    Query = "?search=developer",
                    EmailsSent = 0
                },
                new JobAlertSubscription()
                {
                    Id = new Guid("06bb322d-08a1-4000-b2e0-a8431c166a8c"),
                    Email = "dan@happydance.love",
                    CreateDate = DateTime.Parse("2021-08-02"),
                    Culture = CultureSpanish,
                    Active = true,
                    Query = "?search=engineer&team=Software+Engineering",
                    EmailsSent = 10,
                    LastSendDate = DateTime.Parse("2021-08-01")
                },
                new JobAlertSubscription()
                {
                    Id = new Guid("639245f2-063f-4731-81d1-af27064f8ce2"),
                    Email = "dan@happydance.love",
                    CreateDate = DateTime.Parse("2021-07-01"),
                    Culture = CultureEnglish,
                    Active = false,
                    Query = "?search=banana&country=Canada",
                    EmailsSent = 0
                }
            ];
        }
    }
}
