using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Search.Services;
using Ph.Import.Core;
using Ph.Import.Core.Composing;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// Startup component for Azure search that regenerates lookups etc. if missing on startup.
    /// This component safely kicks off background tasks without blocking the synchronous Initialize method.
    /// </summary>
    public sealed class AzureStartupComponent : ILookupStartupRunner
    {
        public string ImportName => "Azure Search";

        private readonly IDataRespositoryService<AzureJob> dataService;
        private readonly ILookupGenerationService<AzureJob> lookupGen;
        private readonly IIndexManagementService indexMgmt;
        private readonly IOptions<ImportConfig> importConfig;
        private readonly ILogger<AzureStartupComponent> logger;

        public AzureStartupComponent(IDataRespositoryService<AzureJob> dataService, ILookupGenerationService<AzureJob> lookupGenerationService, IIndexManagementService indexManagementService, IOptions<ImportConfig> importConfig, ILogger<AzureStartupComponent> logger)
        {
            this.dataService = dataService;
            this.lookupGen = lookupGenerationService;
            this.indexMgmt = indexManagementService;
            this.importConfig = importConfig;
            this.logger = logger;
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var indexName = indexMgmt.GetIndexName();
                if (string.IsNullOrWhiteSpace(indexName))
                {
                    logger.LogWarning("Cannot generate lookups: index name not set in configuration.");
                    return;
                }

                cancellationToken.ThrowIfCancellationRequested();

                var index = await indexMgmt.GetIndex();
                if (index is null)
                {
                    logger.LogWarning("Cannot generate lookups: index not created or unavailable.");
                    return;
                }

                logger.LogInformation("Creating lookups from index {Index} in {LookupDir}...", index.Value.Name, importConfig.Value.LookUpDirectory);

                cancellationToken.ThrowIfCancellationRequested();

                var jobs = await dataService.GetAllContent(cancellationToken);
                if (jobs == null || jobs.Count == 0)
                {
                    logger.LogWarning("No jobs retrieved from Azure Data Service. Cannot generate lookups.");
                    return;
                }

                cancellationToken.ThrowIfCancellationRequested();

                await lookupGen.GenerateLookupsAsync(jobs, cancellationToken);

                logger.LogInformation(
                    "Lookups generated from {Count} jobs in index {Index}.",
                    jobs.Count, index.Value.Name);
            }
            catch (OperationCanceledException)
            {
                logger.LogInformation("Azure lookup generation was cancelled.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error during Azure lookup generation.");
            }
        }
    }
}
