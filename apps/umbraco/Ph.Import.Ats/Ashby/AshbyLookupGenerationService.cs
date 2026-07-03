using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Import.Services;
using Ph.Azure.Search;
using Ph.Import.Core;
using Ph.Import.Core.Localization;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Import.Ats.Ashby
{
    /// <summary>
    /// Writes out the Ashby lookups (job filters) to disk as JSON files.
    /// </summary>
    public sealed class AshbyLookupGenerationService : AzureLookupGenerationServiceBase
    {
        public AshbyLookupGenerationService(
            IOptions<ImportConfig> importConfigOptions,
            ILogger<AshbyLookupGenerationService> logger,
            IImportHubClientService hubClientService,
            IWebHostEnvironment webHostEnvironment,
            AppCaches appCaches,
            IOptions<MultilingualSearchOptions> multilingualOptions,
            IJobLookupTranslator lookupTranslator)
            : base(importConfigOptions, logger, hubClientService, webHostEnvironment, appCaches, multilingualOptions, lookupTranslator)
        {
        }
    }
}
