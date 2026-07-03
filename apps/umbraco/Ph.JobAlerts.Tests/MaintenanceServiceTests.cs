using Ph.JobAlerts.Services;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Tests the job alert maintenance service which is responsible for cleaning up old subscriptions and ones that have not been activated
    /// </summary>
    [TestClass()]
    public class MaintenanceServiceTests
    {
        private IMaintenanceService maintenanceService = null!;

        [TestInitialize]
        public virtual void SetUp()
        {
            maintenanceService = MockServiceFactory.GetMockMaintenanceService();
        }

        [TestMethod()]
        public async Task DeleteInactiveSubscriptions_OverTwoDaysOld_From2025()
        {
            int deletedCount = await maintenanceService.DeleteInactiveSubscriptionsAsync(2, DateTime.Parse("2025-01-01"));

            Assert.AreEqual(11, deletedCount);
        }

        [TestMethod()]
        public async Task DeleteExpiredSubscriptions_Over24MonthsOld_From2025()
        {
            int deletedCount = await maintenanceService.DeleteExpiredSubscriptionsAsync(24, DateTime.Parse("2025-01-01"));

            Assert.AreEqual(5, deletedCount);
        }

        [TestMethod()]
        public async Task DeleteExpiredSubscriptions_Over6MonthsOld_From2025()
        {
            int deletedCount = await maintenanceService.DeleteExpiredSubscriptionsAsync(6, DateTime.Parse("2025-01-01"));

            Assert.AreEqual(15, deletedCount);
        }

        [TestMethod()]
        public async Task DeleteExpiredSubscriptions_Over24MonthsOld_From2023()
        {
            int deletedCount = await maintenanceService.DeleteExpiredSubscriptionsAsync(24, DateTime.Parse("2023-01-01"));

            Assert.AreEqual(2, deletedCount); // there are two from 2020's
        }
    }
}
