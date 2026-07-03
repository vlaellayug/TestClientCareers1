using Google.Cloud.Talent.V4;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Import.Core;
using Ph.Import.Core.Runner;
using Umbraco.Cms.Infrastructure.HostedServices;

namespace Ph.Gts.Import.Services
{
    /// <summary>
    /// The GTS Import Runner handles import jobs specific to Google Talent Solutions.
    /// </summary>
    public sealed class GtsImportRunner : ImportRunnerBase<Job>
    {
        //Implement the import name
        public override string ImportName => "Google Talent Solutions";

        // Pass all dependencies to the base constructor
        public GtsImportRunner(IOptions<ImportConfig> importConfigOptions, IBackgroundTaskQueue backgroundTaskQueue, ILogger<GtsImportRunner> logger, IServiceScopeFactory scopeFactory)
            : base(importConfigOptions, backgroundTaskQueue, logger, scopeFactory)
        {
            // The body is empty as base class does the hard work
        }
    }
}