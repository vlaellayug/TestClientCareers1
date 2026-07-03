using Google.Cloud.Talent.V4;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// Startup component for GTS that regenerates lookups etc. if missing on startup
    /// </summary>
    public class GtsStartupComponent : ILookupStartupRunner
    {
        public string ImportName => "Google Talent Solutions";

        private readonly IDataRespositoryService<Job> dataService;
        private readonly ILookupGenerationService<Job> lookupGen;
        private readonly IOptions<ImportConfig> importConfig;
        private readonly ILogger<GtsStartupComponent> logger;

        public GtsStartupComponent(IDataRespositoryService<Job> dataService, ILookupGenerationService<Job> lookupGenerationService, IOptions<ImportConfig> importConfig, ILogger<GtsStartupComponent> logger)
        {
            this.dataService = dataService;
            this.lookupGen = lookupGenerationService;
            this.importConfig = importConfig;
            this.logger = logger;
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            try
            {
                logger.LogInformation("Creating lookups for GTS in {LookupDir}...", importConfig.Value.LookUpDirectory);

                cancellationToken.ThrowIfCancellationRequested();

                var jobs = await dataService.GetAllContent(cancellationToken);
                if (jobs is null || jobs.Count == 0)
                {
                    logger.LogWarning("No jobs retrieved from GTS data service. Cannot generate lookups.");
                    return;
                }

                cancellationToken.ThrowIfCancellationRequested();

                await this.lookupGen.GenerateLookupsAsync(jobs, cancellationToken);

                logger.LogInformation(
                    "Lookups generated for GTS using {Count} jobs.", jobs.Count);
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("GTS lookup generation was cancelled.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error during GTS lookup generation.");
            }
        }
    }
}
