using Google.Cloud.Talent.V4;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.Gts.Import.Services;
using Ph.Import.Core;
using Ph.Import.Core.Services;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Cache;

namespace Ph.Import.Ats.WorkdayGts
{
    /// <summary>
    /// This service is responsible for writing out the lookups (the job filters) to disk as JSON files
    /// It also generates hierarchical location lists if the job location contains Country, Region and City info
    /// </summary>
    /// <remarks>
    /// All the heavy lifting is done in the base service, so not much to see, but you can override these methods here if you wish
    /// </remarks>
    public sealed class WorkdayLookupGenerationService : GtsLookupGenerationServiceBase
    {
        public WorkdayLookupGenerationService(IOptions<ImportConfig> importConfigOptions, ILogger<LookupGenerationServiceBase<Job>> logger, IImportHubClientService hubClientService, IWebHostEnvironment webHostEnvironment, AppCaches appCaches) : base(importConfigOptions, logger, hubClientService, webHostEnvironment, appCaches)
        {
        }
    }
}