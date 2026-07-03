using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ph.Ats.SuccessFactors.Services
{
    /// <summary>
    /// Warms the large SuccessFactors entity metadata cache in the background.
    /// </summary>
    public sealed class SuccessFactorsMetadataWarmUpService : BackgroundService
    {
        private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(30);
        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<SuccessFactorsMetadataWarmUpService> logger;

        public SuccessFactorsMetadataWarmUpService(IServiceScopeFactory scopeFactory, ILogger<SuccessFactorsMetadataWarmUpService> logger)
        {
            this.scopeFactory = scopeFactory;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(InitialDelay, stoppingToken);

                using var scope = scopeFactory.CreateScope();
                var metadataService = scope.ServiceProvider.GetRequiredService<SapMetadataService>();

                var warmed = await metadataService.GetAllEntities(stoppingToken);
                if (warmed)
                {
                    logger.LogInformation("SuccessFactors metadata cache warm-up completed.");
                }
                else
                {
                    logger.LogWarning("SuccessFactors metadata cache warm-up did not complete. It will be retried on demand if fallback metadata is required.");
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "SuccessFactors metadata cache warm-up failed.");
            }
        }
    }
}
