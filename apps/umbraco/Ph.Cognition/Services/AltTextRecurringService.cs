using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.HostedServices;

namespace Ph.Cognition.Services
{
    /// <summary>
    /// Recurring service for automatically adding multilingual alt text to media images
    /// </summary>
    /// <remarks>
    /// Note: This needs to be registered in the <see cref="CognitionComposer"/> to run. By default it is disabled.
    /// </remarks>
    public sealed class AltTextRecurringService : RecurringHostedServiceBase
    {
        private readonly IRuntimeState runtimeState;
        private readonly MediaClassifierService mediaClassifierService;
        private readonly ILogger<AltTextRecurringService> logger;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IOptions<FeaturesConfig> featureConfig;

        private static TimeSpan HowOftenWeRepeat => TimeSpan.FromHours(6);
        private static TimeSpan DelayBeforeWeStart => TimeSpan.FromMinutes(5);

        public AltTextRecurringService(IRuntimeState runtimeState, MediaClassifierService mediaClassifierService, ILogger<AltTextRecurringService> logger, IWebHostEnvironment webHostEnvironment, IOptions<FeaturesConfig> featureConfig)
            : base(logger, HowOftenWeRepeat, DelayBeforeWeStart)
        {
            this.runtimeState = runtimeState;
            this.mediaClassifierService = mediaClassifierService;
            this.logger = logger;
            this.webHostEnvironment = webHostEnvironment;
            this.featureConfig = featureConfig;
        }

        public override async Task PerformExecuteAsync(object? state)
        {
            // Don't do anything if the site is not running.
            if (runtimeState.Level != RuntimeLevel.Run)
            {
                return;
            }

            if (!featureConfig.Value.MediaClassifier)
            {
                logger.LogDebug("Media classifier is disabled so Alt Text Image Classifier won't run");
                return;
            }

            if (webHostEnvironment.IsDevelopment())
            {
                logger.LogDebug("Alt Text Image Classifier won't run on schedule in Development environment...");
                return;
            }

            logger.LogInformation("Alt Text Image Classifier recurring service started...");

            await mediaClassifierService.AddAltTextDescriptionsToMedia();

            return;
        }
    }
}
