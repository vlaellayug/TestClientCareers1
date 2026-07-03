using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Ph.JobAlerts.Services;
using Ph.JobAlerts.Services.Mocks;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.JobAlerts.Tests
{
    /// <summary>
    /// Gets mock instances of some job alert services for testing
    /// </summary>
    public static class MockServiceFactory
    {
        public static IStorageService GetMockStorageService() => new MockStorageService();

        public static ISubscriptionService GetMockSubscriptionService() => new SubscriptionService(GetMockStorageService(), Options.Create(new JobAlertConfig()), GetMockSubscriptionServiceLogger());

        public static IMaintenanceService GetMockMaintenanceService() => new MaintenanceService(GetMockStorageService(), Mock.Of<IScopeProvider>(), GetMockMaintenanceServerLogger());

        public static MockAlertCreationService GetMockAlertCreationService()
        {
            var subscriptionService = new SubscriptionService(GetMockStorageService(), Options.Create(new JobAlertConfig()), GetMockSubscriptionServiceLogger());
            return new MockAlertCreationService(subscriptionService);
        }

        public static IAlertSendingService GetMockSenderService() => new MockSendingService(GetMockSubscriptionService(), Options.Create(new JobAlertConfig()));

        public static IEmailBuilderService GetMockEmailBuilderService() => new MockEmailBuilderService();

        public static ILogger<SubscriptionService> GetMockSubscriptionServiceLogger() => Mock.Of<ILogger<SubscriptionService>>();

        public static ILogger<EmailAlertSendingService> GetMockEmailSendingServiceLogger() => Mock.Of<ILogger<EmailAlertSendingService>>();

        public static ILogger<MaintenanceService> GetMockMaintenanceServerLogger() => Mock.Of<ILogger<MaintenanceService>>();
    }
}
