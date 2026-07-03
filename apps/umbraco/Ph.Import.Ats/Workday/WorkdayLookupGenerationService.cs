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

namespace Ph.Import.Ats.Workday
{
    /// <summary>
    /// This service is responsible for writing out the lookups (the job filters) to disk as JSON files
    /// It also generates hierarchical location lists if the job location contains Country, Region and City info
    /// </summary>
    /// <remarks>
    /// All the heavy lifting is done in the base service, so not much to see, but you can override these methods here if you wish
    /// </remarks>
    public sealed class WorkdayLookupGenerationService : AzureLookupGenerationServiceBase
    {
        public WorkdayLookupGenerationService(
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

        //public override async Task<List<AlertModel>> GenerateLookupsAsync(IEnumerable<AzureJob> jobs)
        //{
        //    var response = await base.GenerateLookupsAsync(jobs);

        //    var lookUpFolder = await base.CreateLookUpCacheFolder();

        //    response.Add(await WriteListAsJsonAsync(lookUpFolder, "workingPattern.json", jobs.Select(x => x.WorkPattern).Distinct().Where(x => !string.IsNullOrEmpty(x)).OrderBy(x => x)));

        //    return response;
        //}

    }
}