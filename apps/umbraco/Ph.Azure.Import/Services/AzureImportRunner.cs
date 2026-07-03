using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Import.Core;
using Ph.Import.Core.Runner;
using Ph.Jobs.Contracts;
using Umbraco.Cms.Infrastructure.HostedServices;

namespace Ph.Azure.Import.Services
{
    /// <summary>
    /// The Azure Import Runner handles import jobs specific to Azure Search.
    /// </summary>
    public sealed class AzureImportRunner : ImportRunnerBase<AzureJob>
    {
        // Implement the import name
        public override string ImportName => "Azure Search";

        // Pass all dependencies to the base constructor
        public AzureImportRunner( IOptions<ImportConfig> importConfigOptions, IBackgroundTaskQueue backgroundTaskQueue, ILogger<AzureImportRunner> logger, IServiceScopeFactory scopeFactory)
            : base(importConfigOptions, backgroundTaskQueue, logger, scopeFactory)
        {
            // The body is empty as base class does all the work
        }
    }
}