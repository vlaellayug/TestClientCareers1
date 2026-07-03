using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Azure.Import.Services;
using Ph.Azure.Search;
using Ph.Import.Core;
using Ph.Import.Core.Localization;
using Ph.Import.Core.Services;
using Ph.Jobs.Contracts;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Import.Ats.FakeAts
{
    /// <summary>
    /// Mock service for generating lookup keys.
    /// </summary>
    public class FakeLookupGenerationService : AzureLookupGenerationServiceBase
    {
        public FakeLookupGenerationService(
            IOptions<ImportConfig> importConfigOptions,
            ILogger<LookupGenerationServiceBase<AzureJob>> logger,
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