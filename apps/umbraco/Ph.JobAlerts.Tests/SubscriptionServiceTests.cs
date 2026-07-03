using Ph.JobAlerts.Models;
using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Tests the subscription service
    /// </summary>
    [TestClass()]
    public class SubscriptionServiceTests
    {
        private ISubscriptionService subscriptionService = null!;

        [TestInitialize]
        public virtual void SetUp()
        {
            subscriptionService = MockServiceFactory.GetMockSubscriptionService();
        }

        [TestMethod()]
        public async Task CreateNewSubscriptionTest()
        {
            const string email = "newsub@example.com";
            const string query = "?search=developer";

            var formModel = new SubscriptionFormModel()
            {
                Email = email,
                Query = query,
                Culture = "en-US"
            };

            int initialCount = (await subscriptionService.GetInactiveSubscriptionsAsync()).Count;

            var subscription = await subscriptionService.CreateNewSubscriptionAsync(formModel);

            Assert.IsNotNull(subscription);

            Assert.AreEqual(email, subscription.Email);
            Assert.AreEqual(query, subscription.Query);

            int currentCount = (await subscriptionService.GetInactiveSubscriptionsAsync()).Count;

            Assert.AreEqual(initialCount + 1, currentCount);
        }

        [TestMethod()]
        public async Task ActivateValidSubscriptionTest()
        {
            var response = await subscriptionService.ActivateSubscriptionAsync(new Guid("062d2b09-d8ce-4876-88cb-6a9d86276843"), "test@example.com");

            Assert.IsTrue(response.Success);

            var subscriptions = await subscriptionService.GetActiveSubscriptionsAsync();

            Assert.HasCount(6, subscriptions);
        }

        [TestMethod()]
        public async Task ActivateInValidSubscriptionTest()
        {
            Assert.IsFalse((await subscriptionService.ActivateSubscriptionAsync(new Guid("e81aa3b3-3cff-4589-aa8f-6912c13b5a8b"), "jon@skeet.com")).Success);

            Assert.IsFalse((await subscriptionService.ActivateSubscriptionAsync(new Guid("062d2b09-d8ce-4876-88cb-6a9d86276843"), "nora@skeet.com")).Success);

            var subscriptions = await subscriptionService.GetActiveSubscriptionsAsync();

            Assert.HasCount(5, subscriptions);
        }

        [TestMethod()]
        public async Task ValidUnsubscribeFromSingleTest()
        {
            int initialCount = (await subscriptionService.GetActiveSubscriptionsAsync()).Count;

            Assert.IsTrue((await subscriptionService.UnsubscribeAsync(new Guid("fd903383-3991-44c3-9eef-2f4131deb34c"), "test@example.com", false)).Success);

            int currentCount = (await subscriptionService.GetActiveSubscriptionsAsync()).Count;

            Assert.AreEqual(initialCount - 1, currentCount);
        }

        [TestMethod()]
        public async Task InValidUnsubscribeFromSingleTest()
        {
            int initialCount = (await subscriptionService.GetActiveSubscriptionsAsync()).Count;

            Assert.IsFalse((await subscriptionService.UnsubscribeAsync(new Guid("c4a204b1-7b27-4fe3-b17e-d71e6c50fe9a"), "test@example.com", false)).Success);

            Assert.IsFalse((await subscriptionService.UnsubscribeAsync(new Guid("fd903383-3991-44c3-9eef-2f4131deb34c"), "banana@example.com", false)).Success);

            int currentCount = (await subscriptionService.GetActiveSubscriptionsAsync()).Count;

            Assert.AreEqual(initialCount, currentCount);
        }

        [TestMethod()]
        public async Task ValidUnsubscribeFromAllTest()
        {
            int initialCount = (await subscriptionService.GetActiveSubscriptionsAsync()).Where(x => x.Email == "test@example.com").Count();

            Assert.IsGreaterThan(1, initialCount);

            Assert.IsTrue((await subscriptionService.UnsubscribeAsync(new Guid("fd903383-3991-44c3-9eef-2f4131deb34c"), "test@example.com", true)).Success);

            int currentCount = (await subscriptionService.GetActiveSubscriptionsAsync()).Where(x => x.Email == "test@example.com").Count();

            Assert.AreEqual(0, currentCount);
        }

        [TestMethod()]
        public async Task ValidUnsubscribeFromSingleGmailFormatEmailTest()
        {
            int initialCount = (await subscriptionService.GetActiveSubscriptionsAsync()).Where(x => x.Email == "test+something@gmail.com").Count();

            Assert.AreEqual(1, initialCount);

            Assert.IsTrue((await subscriptionService.UnsubscribeAsync(new Guid("1a9dd019-9201-4796-b783-5ac84659f430"), "test+something@gmail.com", false)).Success);

            int currentCount = (await subscriptionService.GetActiveSubscriptionsAsync()).Where(x => x.Email == "test+something@gmail.com").Count();

            Assert.AreEqual(initialCount - 1, currentCount);
        }

        [TestMethod()]
        public async Task InValidUnsubscribeFromAllTest()
        {
            int initialCount = (await subscriptionService.GetActiveSubscriptionsAsync()).Count;

            Assert.IsFalse((await subscriptionService.UnsubscribeAsync(new Guid("c4a204b1-7b27-4fe3-b17e-d71e6c50fe9a"), "test@example.com", true)).Success);

            Assert.IsFalse((await subscriptionService.UnsubscribeAsync(new Guid("fd903383-3991-44c3-9eef-2f4131deb34c"), "banana@example.com", true)).Success);

            int currentCount = (await subscriptionService.GetActiveSubscriptionsAsync()).Count;

            Assert.AreEqual(initialCount, currentCount);
        }

        [TestMethod()]
        public async Task GetActiveSubscriptions()
        {
            var subscriptions = await subscriptionService.GetActiveSubscriptionsAsync();

            Assert.HasCount(5, subscriptions);
        }

        [TestMethod()]
        public async Task GetInactiveActiveSubscriptions()
        {
            var subscriptions = await subscriptionService.GetInactiveSubscriptionsAsync();

            Assert.HasCount(12, subscriptions);
        }

        [TestMethod()]
        public async Task GetAllSubscriptions()
        {
            var subscriptions = await subscriptionService.GetAllSubscriptionsAsync();

            Assert.HasCount(17, subscriptions);
        }

        [TestMethod()]
        public async Task InValidVerifyNumberOfSubscriptionsCreated()
        {
            var verified = await subscriptionService.VerifyNumberOfSubscriptionsCreatedAsync("test+something@gmail.com", TimeSpan.FromDays(1));
            var verified2 = await subscriptionService.VerifyNumberOfSubscriptionsCreatedAsync("test+anotheralert@gmail.com", TimeSpan.FromDays(1));

            Assert.IsFalse(verified.IsValid);
            Assert.IsFalse(verified2.IsValid);
        }

        [TestMethod()]
        public async Task ValidVerifyNumberOfSubscriptionsCreated()
        {
            var verified = await subscriptionService.VerifyNumberOfSubscriptionsCreatedAsync("abc+more@gmail.com", TimeSpan.FromDays(3));

            Assert.IsLessThanOrEqualTo(verified.MaxAllowedSubscriptions, verified.NumberOfSubscriptions);

            Assert.IsTrue(verified.IsValid);
        }

        [TestMethod()]
        public async Task InvalidVerifyNumberOfSubscriptionsCreated()
        {
            var verified = await subscriptionService.VerifyNumberOfSubscriptionsCreatedAsync("test+something@gmail.com", TimeSpan.FromDays(1));

            Assert.AreEqual(11, verified.NumberOfSubscriptions);

            Assert.IsGreaterThan(verified.MaxAllowedSubscriptions, verified.NumberOfSubscriptions);

            Assert.IsFalse(verified.IsValid);
        }

        [TestMethod()]
        public async Task ValidGetAllSubscriptionsByEmail()
        {
            var subscriptions = await subscriptionService.GetAllSubscriptionsByEmailAsync("test+something@gmail.com", TimeSpan.FromDays(1));

            Assert.HasCount(11, subscriptions);
        }

        [TestMethod()]
        [DataRow("name+something@gmail.com", "name%@gmail.com")]
        [DataRow("something@gmail.com", "something@gmail.com")]
        [DataRow("something+@gmail.com", "something%@gmail.com")]
        [DataRow("name@gmail+something.com", "name@gmail+something.com")]
        [DataRow("name+darren+banana@gmail.com", "name%@gmail.com")]
        public void NormaliseEmailAddress(string email, string expected)
        {
            Assert.AreEqual(expected, subscriptionService.NormaliseEmailAddress(email));
        }
    }
}
