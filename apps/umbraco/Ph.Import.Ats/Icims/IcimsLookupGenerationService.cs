using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Import.Services;
using Ph.Azure.Search;
using Ph.Import.Core;
using Ph.Import.Core.Localization;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Import.Ats.Icims
{
    /// <summary>
    /// Generates lookup (filter facet) JSON files for jobs sourced from iCIMS.
    /// All heavy lifting is in the base; override only if iCIMS needs custom lookups.
    /// </summary>
    public sealed class IcimsLookupGenerationService : AzureLookupGenerationServiceBase
    {
        public IcimsLookupGenerationService(
            IOptions<ImportConfig> importConfigOptions,
            ILogger<IcimsLookupGenerationService> logger,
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
